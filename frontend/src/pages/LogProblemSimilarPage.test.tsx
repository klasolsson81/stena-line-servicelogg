import type { QueryClient } from '@tanstack/react-query';
import { screen, waitFor } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { signInAs } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { paths } from '../paths';
import { similarProblemsKey } from '../problems/similarProblems';
import { createQueryClient } from '../lib/queryClient';
import { renderAt } from '../test/renderAt';

// The open problem that the API finds, as ProblemDto in the backend.
const existing = {
  id: '3f2a9c1e-5b7d-4e8a-9c0b-1d2e3f4a5b6c',
  unitType: 'Ship',
  unitId: 1,
  unitName: 'M/S Nordvind',
  reportedDeparture: null,
  resolvedDeparture: null,
  category: 'Cabin',
  location: 'Hytt 402',
  severity: 'Medium',
  description: 'Kranen i badrummet droppar',
  status: 'Open',
  closingNote: null,
  assigneeName: null,
  createdByName: 'Sara Ek',
  createdAt: '2026-12-09T13:32:00Z',
  closedByName: null,
  closedAt: null,
  isFlagged: false,
  canEdit: true,
};

const saved = { ...existing, id: '7c9e6679-7425-40de-944b-e07fc1f90ae7', location: 'Hytt 402' };

const emptyOverview = {
  unitType: 'Ship',
  unitId: 1,
  unitName: 'M/S Nordvind',
  currentDeparture: null,
  problems: [],
};

type Answer = Response | (() => Response);

// GET /api/problems/similar answers as the test says. The overview that follows a save or a cancel gets an
// empty list, and the save gets the saved problem.
function stubServer(similar: Answer) {
  const fetchMock = vi.fn((url: string, init?: RequestInit) => {
    const { pathname } = new URL(url);
    const method = init?.method ?? 'GET';
    if (method === 'GET' && pathname === '/api/problems/similar') {
      return Promise.resolve(typeof similar === 'function' ? similar() : similar.clone());
    }
    if (method === 'GET' && pathname === '/api/problems') {
      return Promise.resolve(jsonResponse(200, emptyOverview));
    }
    if (method === 'GET' && pathname.startsWith('/api/problems/')) {
      return Promise.resolve(jsonResponse(200, existing));
    }
    if (method === 'POST' && pathname === '/api/problems') {
      return Promise.resolve(jsonResponse(201, saved));
    }
    return Promise.reject(new Error(`Unexpected call: ${method} ${url}`));
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function callsTo(fetchMock: ReturnType<typeof vi.fn>, method: string, path: string) {
  return (fetchMock.mock.calls as [string, RequestInit | undefined][]).filter(
    ([url, init]) => (init?.method ?? 'GET') === method && new URL(url).pathname === path,
  );
}

async function openForm(queryClient?: QueryClient) {
  signInAs('Personal');
  const router = renderAt('/problems/new', queryClient);
  await screen.findByRole('heading', { level: 1, name: 'Logga problem' });
  return router;
}

async function pickCategoryAndLocation(user: UserEvent, location = '  hytt 402 ') {
  await user.click(screen.getByRole('radio', { name: 'Hytt' }));
  await user.type(screen.getByRole('textbox', { name: 'Plats' }), location);
}

async function fillInTheRest(user: UserEvent) {
  await user.click(screen.getByRole('radio', { name: 'Medel' }));
  await user.type(screen.getByRole('textbox', { name: 'Beskrivning' }), 'Kranen droppar');
}

// The visible card. The announcement is a separate live region that is always on the page.
const warning = async () =>
  (await screen.findByRole('link', { name: /Hytt, Hytt 402/ })).closest('li') as HTMLElement;
const announcement = () => screen.getByRole('status');

describe('Logga problem: varning vid liknande öppet problem (V-3, UC-1.A3)', () => {
  it('AK-1.4.1: varnar med en länk till det öppna problemet när kategori och plats är ifyllda', async () => {
    const fetchMock = stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();

    await pickCategoryAndLocation(user);

    const item = await warning();
    expect(item).toHaveTextContent('Hytt, Hytt 402');
    expect(item).toHaveTextContent('Kranen i badrummet droppar');
    expect(item).toHaveTextContent('Sara Ek');
    expect(screen.getByRole('link', { name: /Hytt, Hytt 402/ })).toHaveAttribute(
      'href',
      `/problems/${existing.id}`,
    );
    // The place is sent as the user wrote it, without the spaces around it. The API does the rest.
    const [url] = callsTo(fetchMock, 'GET', '/api/problems/similar')[0] ?? [];
    expect(new URL(url as string).searchParams.get('category')).toBe('Cabin');
    expect(new URL(url as string).searchParams.get('location')).toBe('hytt 402');
  });

  it('AK-1.4.1: live-regionen finns på sidan före svaret och får varningen och knappens nya namn efteråt', async () => {
    stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();
    const region = announcement();
    expect(region).toBeEmptyDOMElement();

    await pickCategoryAndLocation(user);
    await warning();

    // The same element as before: a status that is mounted with its text already in it is not read out.
    expect(announcement()).toBe(region);
    expect(region).toHaveTextContent('Liknande öppet problem finns');
    expect(region).toHaveTextContent('Spara ändå');
    expect(screen.getAllByRole('status')).toHaveLength(1);
  });

  it('AK-1.4.1: användaren kan ändå skicka in, med samma fyra fält som annars', async () => {
    const fetchMock = stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();
    await pickCategoryAndLocation(user);
    await warning();
    await fillInTheRest(user);

    await user.click(screen.getByRole('button', { name: 'Spara ändå' }));

    await waitFor(() => expect(callsTo(fetchMock, 'POST', '/api/problems')).toHaveLength(1));
    const body = JSON.parse(callsTo(fetchMock, 'POST', '/api/problems')[0]?.[1]?.body as string);
    expect(body).toEqual({
      category: 'Cabin',
      location: 'hytt 402',
      severity: 'Medium',
      description: 'Kranen droppar',
    });
  });

  it('AK-1.4.1: efter Spara ändå frågar sidan inte igen medan den lämnas', async () => {
    const fetchMock = stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();
    await pickCategoryAndLocation(user);
    await warning();
    await fillInTheRest(user);
    const asked = callsTo(fetchMock, 'GET', '/api/problems/similar').length;

    await user.click(screen.getByRole('button', { name: 'Spara ändå' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/api/problems')).not.toHaveLength(0));
    // Time for a read that was started by the save to be sent after the navigation too.
    await new Promise((resolve) => setTimeout(resolve, 600));
    expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).toHaveLength(asked);
  });

  it('AK-1.4.1: efter Spara ändå markeras svaret som gammalt i stället för att tas bort medan sidan är kvar', async () => {
    stubServer(jsonResponse(200, [existing]));
    const queryClient = createQueryClient();
    const user = userEvent.setup();
    await openForm(queryClient);
    await pickCategoryAndLocation(user);
    await warning();
    await fillInTheRest(user);

    await user.click(screen.getByRole('button', { name: 'Spara ändå' }));
    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();

    // removeQueries would take the answer away under a page that is still mounted, which starts a new read.
    const answers = queryClient.getQueryCache().findAll({ queryKey: similarProblemsKey });
    expect(answers.length).toBeGreaterThan(0);
    expect(answers.every((answer) => answer.state.isInvalidated)).toBe(true);
  });

  it('AK-1.4.1: användaren kan avbryta, och inget problem sparas', async () => {
    const fetchMock = stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();
    await pickCategoryAndLocation(user);
    await warning();

    await user.click(screen.getByRole('link', { name: 'Avbryt' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(callsTo(fetchMock, 'POST', '/api/problems')).toHaveLength(0);
  });

  it('AK-1.4.1: efter Avbryt säger översikten att inget sparades, och fokus står på meddelandet', async () => {
    stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    await openForm();
    await pickCategoryAndLocation(user);
    await warning();

    await user.click(screen.getByRole('link', { name: 'Avbryt' }));

    const notice = await screen.findByRole('status');
    expect(notice).toHaveTextContent(
      'Inget nytt problem sparades. Det liknande problemet finns i listan.',
    );
    expect(notice).toHaveFocus();
  });

  it('AK-1.4.1: meddelandet efter Avbryt visas en gång, inte igen när användaren går Bakåt till översikten', async () => {
    stubServer(jsonResponse(200, [existing]));
    const user = userEvent.setup();
    const router = await openForm();
    await pickCategoryAndLocation(user);
    await warning();
    await user.click(screen.getByRole('link', { name: 'Avbryt' }));
    expect(await screen.findByRole('status')).toHaveTextContent('Inget nytt problem sparades');

    await router.navigate(paths.logProblem);
    await screen.findByRole('heading', { level: 1, name: 'Logga problem' });
    await router.navigate(-1);

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(screen.queryByText(/Inget nytt problem sparades/)).not.toBeInTheDocument();
  });

  it('AK-1.4.1: ger ingen varning och inget extra tryck när inget liknande problem finns', async () => {
    const fetchMock = stubServer(jsonResponse(200, []));
    const user = userEvent.setup();
    await openForm();

    await pickCategoryAndLocation(user, 'Hytt 999');
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).toHaveLength(1));
    await fillInTheRest(user);
    expect(announcement()).toBeEmptyDOMElement();
    expect(screen.queryByRole('link', { name: /Hytt, Hytt 402/ })).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Spara problem' }));

    await waitFor(() => expect(callsTo(fetchMock, 'POST', '/api/problems')).toHaveLength(1));
  });

  it('frågar en gång när platsen är skriven, inte för varje tecken, och inte före kategorin', async () => {
    const fetchMock = stubServer(jsonResponse(200, []));
    const user = userEvent.setup();
    await openForm();

    await user.type(screen.getByRole('textbox', { name: 'Plats' }), 'Hytt 402');
    await user.click(screen.getByRole('radio', { name: 'Hytt' }));

    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).toHaveLength(1));
    await new Promise((resolve) => setTimeout(resolve, 600));
    expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).toHaveLength(1);
  });

  it('frågar inte när platsen bara är blanksteg', async () => {
    const fetchMock = stubServer(jsonResponse(200, []));
    const user = userEvent.setup();
    await openForm();

    await pickCategoryAndLocation(user, '   ');
    await new Promise((resolve) => setTimeout(resolve, 600));

    expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).toHaveLength(0);
  });

  it('blockerar inte inskick när frågan misslyckas, och visar ingen varning', async () => {
    const fetchMock = stubServer(jsonResponse(500, { status: 500 }));
    const user = userEvent.setup();
    await openForm();
    await pickCategoryAndLocation(user);
    await waitFor(() =>
      expect(callsTo(fetchMock, 'GET', '/api/problems/similar')).not.toHaveLength(0),
    );
    await fillInTheRest(user);

    expect(announcement()).toBeEmptyDOMElement();
    expect(screen.queryByRole('link', { name: /Hytt, Hytt 402/ })).toBeNull();
    await user.click(screen.getByRole('button', { name: 'Spara problem' }));

    await waitFor(() => expect(callsTo(fetchMock, 'POST', '/api/problems')).toHaveLength(1));
  });
});
