import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { signInAs } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';
import { stubApi } from '../test/fakeApi';

// HandoverNoteDto in the API. 13:32 UTC is 14:32 in Stockholm.
const note = {
  id: 'b3a1c2d4-1111-4222-8333-444455556666',
  text: 'Tekniker bokad till hamnuppehållet kl. 14:00',
  authorName: 'Henrik Berg',
  createdAt: '2026-12-09T13:32:00Z',
};

const openProblem = {
  id: '0b6f1c2e-1111-4a5b-8c6d-000000000001',
  unitType: 'Ship',
  unitId: 1,
  unitName: 'M/S Nordvind',
  reportedDeparture: null,
  resolvedDeparture: null,
  category: 'Cabin',
  location: 'Hytt 7312',
  severity: 'High',
  description: 'Beskrivning av Hytt 7312',
  status: 'Open',
  closingNote: null,
  assigneeName: null,
  createdByName: 'Malin Lind',
  createdAt: '2026-12-09T08:00:00Z',
  closedByName: null,
  closedAt: null,
};

const overview = (unitType: string, unitName: string, problems: unknown[]) => ({
  unitType,
  unitId: 1,
  unitName,
  currentDeparture: null,
  problems,
});

const withProblems = overview('Ship', 'M/S Nordvind', [openProblem]);
const withoutProblems = overview('Ship', 'M/S Nordvind', []);

function isBefore(first: HTMLElement, second: HTMLElement) {
  return Boolean(first.compareDocumentPosition(second) & Node.DOCUMENT_POSITION_FOLLOWING);
}

const cardName = 'Överlämning från förra skiftet';

async function findCard() {
  return within(await screen.findByRole('region', { name: cardName }));
}

describe('Överlämningskortet i översikten (V-2)', () => {
  it('AK-2.2.2: visar den senaste anteckningen med författare och tid överst, ovanför resten av översikten', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');

    const card = await findCard();
    expect(await card.findByText('Tekniker bokad till hamnuppehållet kl. 14:00')).toBeVisible();
    expect(await card.findByText('Henrik Berg, skiftledare · 9 dec. 14:32')).toBeVisible();
    const heading = screen.getByRole('heading', { level: 1, name: 'Översikt för enheten' });
    const region = screen.getByRole('region', { name: 'Överlämning från förra skiftet' });
    expect(heading.compareDocumentPosition(region) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('AK-2.2.2: ligger ovanför listan med öppna problem', async () => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(200, note),
      'GET /api/problems': jsonResponse(200, withProblems),
    });
    signInAs('Personal');

    renderAt('/');

    const list = await screen.findByRole('list', { name: /Öppna problem/ });
    expect(isBefore(await screen.findByRole('region', { name: cardName }), list)).toBe(true);
  });

  it('AK-2.2.2: ligger ovanför texten om att inga problem är öppna', async () => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(200, note),
      'GET /api/problems': jsonResponse(200, withoutProblems),
    });
    signInAs('Personal');

    renderAt('/');

    const empty = await screen.findByText('Inga öppna problem på enheten.');
    expect(isBefore(await screen.findByRole('region', { name: cardName }), empty)).toBe(true);
  });

  it('AK-2.2.3: visar anteckningen överst, ovanför listan, i en terminals översikt', async () => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(200, { ...note, text: 'Skylten är lagad.' }),
      'GET /api/problems': jsonResponse(
        200,
        overview('Terminal', 'Terminal Göteborg', [
          { ...openProblem, unitType: 'Terminal', unitName: 'Terminal Göteborg' },
        ]),
      ),
    });
    signInAs('Personal');

    renderAt('/');

    const card = await findCard();
    expect(await card.findByText('Skylten är lagad.')).toBeVisible();
    const list = await screen.findByRole('list', { name: /Öppna problem/ });
    expect(isBefore(screen.getByRole('region', { name: cardName }), list)).toBe(true);
    expect(screen.getByRole('heading', { level: 1, name: 'Terminal Göteborg' })).toBeVisible();
  });

  it('AK-2.2.2: skickar inget enhets-id, eftersom enheten läses ur token', async () => {
    const fetchMock = stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');
    await findCard();

    expect(fetchMock.mock.calls[0]?.[0]).toMatch(/\/api\/handover-notes\/latest$/);
  });

  it('AK-1.2.3: visar att ingen anteckning finns ännu när API:t svarar 204', async () => {
    stubApi({ 'GET /api/handover-notes/latest': new Response(null, { status: 204 }) });
    signInAs('Personal');

    renderAt('/');

    expect(await (await findCard()).findByText('Ingen anteckning ännu.')).toBeVisible();
  });

  it('AK-2.2.4: visar Skriv ny för skiftledaren', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Skiftledare');

    renderAt('/');

    expect((await findCard()).getByRole('link', { name: 'Skriv ny' })).toHaveAttribute(
      'href',
      '/handover-notes/new',
    );
  });

  it('AK-2.2.4: visar inte Skriv ny för personal', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');

    expect((await findCard()).queryByRole('link', { name: 'Skriv ny' })).not.toBeInTheDocument();
  });

  it('har en tryckyta på minst 44 px för Skriv ny', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Skiftledare');

    renderAt('/');

    expect((await findCard()).getByRole('link', { name: 'Skriv ny' })).toHaveClass('min-h-14');
  });

  it('visar laddning medan anteckningen hämtas', async () => {
    stubApi({ 'GET /api/handover-notes/latest': () => new Promise<Response>(() => undefined) });
    signInAs('Personal');

    renderAt('/');

    expect(await screen.findByRole('status')).toHaveTextContent('Laddar');
  });

  it.each([
    [500, 'Något gick fel på servern.'],
    [403, 'Du har inte behörighet till det här.'],
    [404, 'Det du söker finns inte.'],
  ])('visar felet för %i med Försök igen, och översikten finns kvar', async (status, message) => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(
        status,
        { status },
        'application/problem+json',
      ),
      'GET /api/problems': jsonResponse(200, withoutProblems),
    });
    signInAs('Personal');

    renderAt('/');

    const card = await findCard();
    expect(await card.findByRole('alert')).toHaveTextContent(message);
    expect(card.getByRole('button', { name: 'Försök igen' })).toBeVisible();
    expect(screen.getByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
  });

  it('visar felet när servern inte går att nå, och hämtar igen med Försök igen', async () => {
    let answer: () => Response | Promise<Response> = () =>
      Promise.reject(new TypeError('Failed to fetch'));
    stubApi({
      'GET /api/handover-notes/latest': () => answer(),
      'GET /api/problems': jsonResponse(200, withoutProblems),
    });
    signInAs('Personal');
    const user = userEvent.setup();
    renderAt('/');
    const card = await findCard();
    expect(await card.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');

    answer = () => jsonResponse(200, note);
    await user.click(card.getByRole('button', { name: 'Försök igen' }));

    expect(await card.findByText(note.text)).toBeVisible();
  });

  it('visar ett gemensamt fel i stället för två Försök igen när både kortet och listan misslyckas', async () => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(
        500,
        { status: 500 },
        'application/problem+json',
      ),
      'GET /api/problems': jsonResponse(500, { status: 500 }, 'application/problem+json'),
    });
    signInAs('Personal');

    renderAt('/');

    const card = await findCard();
    expect(await card.findByText('Anteckningen kan inte visas just nu.')).toBeVisible();
    expect(await screen.findByRole('alert')).toBeVisible();
    expect(screen.getAllByRole('button', { name: 'Försök igen' })).toHaveLength(1);
    expect(screen.getAllByRole('alert')).toHaveLength(1);
  });

  it('AK-2.2.3: visar för Ruttansvarig anteckningen för den valda enheten, utan Skriv ny', async () => {
    const answers: Record<string, unknown> = {
      '/api/ships': [{ id: 1, name: 'M/S Nordvind' }],
      '/api/terminals': [{ id: 2, name: 'Terminal Göteborg' }],
      '/api/problems?shipId=1': withProblems,
      '/api/problems?terminalId=2': {
        unitType: 'Terminal',
        unitId: 2,
        unitName: 'Terminal Göteborg',
        problems: [],
      },
      '/api/handover-notes/latest?shipId=1': { ...note, text: 'Fartygets anteckning.' },
      '/api/handover-notes/latest?terminalId=2': { ...note, text: 'Terminalens anteckning.' },
    };
    const requested: string[] = [];
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string) => {
        const { pathname, search } = new URL(url);
        requested.push(pathname + search);
        const body = answers[pathname + search];
        return Promise.resolve(
          body ? jsonResponse(200, body) : new Response(null, { status: 204 }),
        );
      }),
    );
    signInAs('Ruttansvarig');
    const user = userEvent.setup();
    renderAt('/');

    expect(await (await findCard()).findByText('Fartygets anteckning.')).toBeVisible();
    const list = await screen.findByRole('list', { name: /Öppna problem/ });
    expect(isBefore(screen.getByRole('region', { name: cardName }), list)).toBe(true);
    await user.click(screen.getByRole('link', { name: 'Terminal Göteborg' }));

    expect(await (await findCard()).findByText('Terminalens anteckning.')).toBeVisible();
    expect(requested).toContain('/api/handover-notes/latest?terminalId=2');
    expect(screen.queryByRole('link', { name: 'Skriv ny' })).not.toBeInTheDocument();
  });
});
