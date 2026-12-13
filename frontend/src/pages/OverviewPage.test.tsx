import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { describe, expect, it, vi } from 'vitest';
import { createQueryClient } from '../lib/queryClient';
import { problemKey } from '../problems/problem';
import { routes } from '../routes';
import { signInAs } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';

function problem(id: string, severity: string, location: string, createdAt: string) {
  return {
    id,
    unitType: 'Ship',
    unitId: 1,
    unitName: 'M/S Nordvind',
    reportedDeparture: null,
    resolvedDeparture: null,
    category: 'Cabin',
    location,
    severity,
    description: `Beskrivning av ${location}`,
    status: 'Open',
    closingNote: null,
    assigneeName: null,
    createdByName: 'Malin Lind',
    createdAt,
    closedByName: null,
    closedAt: null,
    isFlagged: false,
    canEdit: false,
  };
}

// The example in AK-1.2.1 as GET /api/problems answers it: already sorted, High first.
const high = problem(
  '0b6f1c2e-1111-4a5b-8c6d-000000000001',
  'High',
  'Hytt 7312',
  '2026-12-09T08:00:00Z',
);
const medium = problem(
  '0b6f1c2e-2222-4a5b-8c6d-000000000002',
  'Medium',
  'Hytt 402',
  '2026-12-09T07:30:00Z',
);
const low = problem(
  '0b6f1c2e-3333-4a5b-8c6d-000000000003',
  'Low',
  'Café däck 7',
  '2026-12-09T07:00:00Z',
);

const nordvind = {
  unitType: 'Ship',
  unitId: 1,
  unitName: 'M/S Nordvind',
  currentDeparture: {
    id: 12,
    code: 'AVG-261209-N1',
    from: 'Göteborg',
    to: 'Frederikshavn',
    departsAt: '2026-12-09T06:30:00Z',
  },
  problems: [high, medium, low],
};

const gothenburg = {
  unitType: 'Terminal',
  unitId: 2,
  unitName: 'Terminal Göteborg',
  currentDeparture: null,
  problems: [{ ...low, unitType: 'Terminal', unitId: 2, unitName: 'Terminal Göteborg' }],
};

const ships = [
  { id: 1, name: 'M/S Nordvind' },
  { id: 2, name: 'M/S Sydvind' },
];
const terminals = [
  { id: 1, name: 'Terminal Frederikshavn' },
  { id: 2, name: 'Terminal Göteborg' },
];

// Answers each GET by its path and query. Anything else gets 204, for example Logga ut.
function respondByPath(answers: Record<string, () => Response>) {
  const fetchMock = vi.fn((url: string) => {
    const { pathname, search } = new URL(url);
    const answer = answers[pathname + search];
    return Promise.resolve(answer ? answer() : new Response(null, { status: 204 }));
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function requestedPaths(fetchMock: ReturnType<typeof respondByPath>) {
  return fetchMock.mock.calls.map(([url]) => {
    const { pathname, search } = new URL(url);
    return pathname + search;
  });
}

const newHigh = problem(
  '0b6f1c2e-1111-4a5b-8c6d-000000000004',
  'High',
  'Wifi däck 8',
  '2026-11-16T07:40:00Z',
);

function problemRows() {
  return within(screen.getByRole('list', { name: /Öppna problem/ })).getAllByRole('listitem');
}

describe('Översikt för enheten (V-2)', () => {
  it('AK-1.2.1: listar problemen med Hög överst, sedan Medel och sist Låg, som API:t sorterar dem', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(problemRows().map((row) => within(row).getByRole('link').textContent)).toEqual([
      expect.stringMatching(/^Hög.*Hytt 7312/),
      expect.stringMatching(/^Medel.*Hytt 402/),
      expect.stringMatching(/^Låg.*Café däck 7/),
    ]);
    expect(screen.getByRole('heading', { level: 2, name: /Öppna problem 3/ })).toBeVisible();
    expect(screen.getByText('Hög först')).toBeVisible();
  });

  it('AK-2.3.1: markerar ett Hög-problem som varit öppet mer än ett skift, och bara det', async () => {
    signInAs('Skiftledare');
    respondByPath({
      '/api/problems': () =>
        jsonResponse(200, {
          ...nordvind,
          problems: [{ ...high, isFlagged: true }, newHigh, medium, low],
        }),
    });
    // A High problem from the current shift has no mark: the mark comes from isFlagged, not from the severity.

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    const [flagged, ...others] = problemRows();
    expect(within(flagged).getByText('Öppen mer än ett skift')).toBeVisible();
    for (const row of others) {
      expect(within(row).queryByText('Öppen mer än ett skift')).not.toBeInTheDocument();
    }
  });

  it('visar plats, beskrivning, kategori, tid och vem som loggade problemet på raden', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    const row = within(problemRows()[0]);
    expect(row.getByText('Hytt 7312')).toBeVisible();
    expect(row.getByText('Beskrivning av Hytt 7312')).toBeVisible();
    expect(row.getByText('Hytt')).toBeVisible();
    expect(row.getByText('Malin Lind')).toBeVisible();
    // 08:00 UTC is 09:00 in Stockholm.
    expect(row.getByText('9 dec. 09:00')).toBeVisible();
  });

  it('leder från varje rad till problemet i V-4', async () => {
    signInAs('Skiftledare');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    expect(problemRows().map((row) => within(row).getByRole('link'))).toEqual([
      expect.objectContaining({ pathname: `/problems/${high.id}` }),
      expect.objectContaining({ pathname: `/problems/${medium.id}` }),
      expect.objectContaining({ pathname: `/problems/${low.id}` }),
    ]);
  });

  it('visar fartygets pågående avgång i rubriken', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    expect(screen.getByText('Avgång 9 dec. 07:30')).toBeVisible();
    expect(screen.getByText(/Göteborg/)).toHaveTextContent('Göteborg till Frederikshavn');
  });

  it('visar terminalen utan avgång', async () => {
    signInAs('Skiftledare');
    respondByPath({ '/api/problems': () => jsonResponse(200, gothenburg) });

    renderAt('/');

    await screen.findByRole('heading', { level: 1, name: 'Terminal Göteborg' });
    expect(screen.queryByText(/^Avgång/)).not.toBeInTheDocument();
    expect(problemRows()).toHaveLength(1);
  });

  it('visar ett tomt läge när enheten inte har några öppna problem', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, { ...nordvind, problems: [] }) });

    renderAt('/');

    expect(await screen.findByText('Inga öppna problem på enheten.')).toBeVisible();
    expect(screen.queryByRole('list', { name: /Öppna problem/ })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Logga problem' })).toBeVisible();
  });

  it('visar inte sorteringen "Hög först" över en tom lista', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, { ...nordvind, problems: [] }) });

    renderAt('/');

    await screen.findByText('Inga öppna problem på enheten.');
    expect(screen.queryByText('Hög först')).not.toBeInTheDocument();
  });

  it('visar felet med Försök igen när listan inte går att hämta, och listan efter ett nytt försök', async () => {
    signInAs('Personal');
    let answer = () => jsonResponse(500, { status: 500 }, 'application/problem+json');
    respondByPath({ '/api/problems': () => answer() });
    const user = userEvent.setup();
    renderAt('/');

    expect(await screen.findByRole('alert')).toHaveTextContent('Något gick fel på servern.');
    answer = () => jsonResponse(200, nordvind);
    await user.click(screen.getByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(problemRows()).toHaveLength(3);
  });

  it('visar Logga problem för personal och skiftledare', async () => {
    signInAs('Skiftledare');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    expect(await screen.findByRole('link', { name: 'Logga problem' })).toHaveAttribute(
      'href',
      '/problems/new',
    );
  });

  // Phone views on a computer get the readable width of V-3 to V-6, not the width of the window (#150).
  it.each(['Personal', 'Skiftledare'] as const)(
    'begränsar bredden för %s, som V-3 till V-6',
    async (role) => {
      signInAs(role);
      respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

      renderAt('/');

      const heading = await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
      expect(heading.closest('.max-w-2xl')).not.toBeNull();
    },
  );

  it('visar Logga problem före listan, som i prototypen', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    const logProblem = await screen.findByRole('link', { name: 'Logga problem' });
    const list = await screen.findByRole('list', { name: /Öppna problem/ });
    expect(
      logProblem.compareDocumentPosition(list) & Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
  });

  // In a phone the bar is fixed at the bottom. The space that keeps the end of the list above it
  // must come after the list, not between the heading and the list.
  it('lämnar plats för knappraden efter listan, inte ovanför den', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/');

    const list = await screen.findByRole('list', { name: /Öppna problem/ });
    const spacer = document.querySelector('[data-dock-spacer]');
    expect(spacer).not.toBeNull();
    expect(list.compareDocumentPosition(spacer!) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('MB-1.3: frågar inte efter fartyg och terminaler för personal, eftersom API:t läser enheten ur tokenen', async () => {
    signInAs('Personal');
    const fetchMock = respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });

    renderAt('/?shipId=2');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    // The unit comes from the token for both calls, so no unit id is sent.
    expect(requestedPaths(fetchMock).sort()).toEqual([
      '/api/handover-notes/latest',
      '/api/problems',
    ]);
    expect(screen.queryByRole('navigation', { name: 'Enheter på rutten' })).not.toBeInTheDocument();
  });

  it('behåller kvittensen efter en sparning ovanför listan', async () => {
    signInAs('Personal');
    respondByPath({ '/api/problems': () => jsonResponse(200, nordvind) });
    const queryClient = createQueryClient();
    queryClient.setQueryData(problemKey(high.id), high);
    const router = createMemoryRouter(routes, {
      initialEntries: [{ pathname: '/', state: { savedProblemId: high.id } }],
    });

    render(
      <QueryClientProvider client={queryClient}>
        <RouterProvider router={router} />
      </QueryClientProvider>,
    );

    expect(await screen.findByText('Problemet är sparat.')).toBeVisible();
    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(problemRows()).toHaveLength(3);
  });
});

describe('Översikt för enheten (V-2) för Ruttansvarig', () => {
  const routeManagerAnswers = {
    '/api/ships': () => jsonResponse(200, ships),
    '/api/terminals': () => jsonResponse(200, terminals),
    '/api/problems?shipId=1': () => jsonResponse(200, nordvind),
    '/api/problems?terminalId=2': () => jsonResponse(200, gothenburg),
  };

  it('AK-1.2.2: visar det första fartyget och alla fartyg och terminaler att växla mellan', async () => {
    signInAs('Ruttansvarig');
    respondByPath(routeManagerAnswers);

    renderAt('/');

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    const units = screen.getByRole('navigation', { name: 'Enheter på rutten' });
    expect(
      within(units)
        .getAllByRole('link')
        .map((link) => link.textContent),
    ).toEqual(['M/S Nordvind', 'M/S Sydvind', 'Terminal Frederikshavn', 'Terminal Göteborg']);
    expect(within(units).getByRole('link', { name: 'M/S Nordvind' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(problemRows()).toHaveLength(3);
  });

  it('behåller hela bredden, eftersom läsläget är i datorformat', async () => {
    signInAs('Ruttansvarig');
    respondByPath(routeManagerAnswers);

    renderAt('/');

    const heading = await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    expect(heading.closest('.max-w-2xl')).toBeNull();
  });

  it('AK-1.2.2: växlar till en terminal och hämtar terminalens problem', async () => {
    signInAs('Ruttansvarig');
    const fetchMock = respondByPath(routeManagerAnswers);
    const user = userEvent.setup();
    renderAt('/');
    const units = await screen.findByRole('navigation', { name: 'Enheter på rutten' });

    await user.click(await within(units).findByRole('link', { name: 'Terminal Göteborg' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Terminal Göteborg' }),
    ).toBeVisible();
    expect(within(units).getByRole('link', { name: 'Terminal Göteborg' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    expect(requestedPaths(fetchMock)).toContain('/api/problems?terminalId=2');
    expect(problemRows()).toHaveLength(1);
  });

  it('AK-1.2.2: visar läsläget utan knappar för att skapa, redigera eller stänga problem', async () => {
    signInAs('Ruttansvarig');
    respondByPath(routeManagerAnswers);

    renderAt('/?shipId=1');

    await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' });
    expect(screen.getByText(/^Läsläge:/)).toBeVisible();
    expect(screen.queryByRole('link', { name: 'Logga problem' })).not.toBeInTheDocument();
    expect(screen.getAllByRole('button').map((button) => button.textContent)).toEqual(['Logga ut']);
    expect(screen.queryByRole('link', { name: /Redigera|Stäng/ })).not.toBeInTheDocument();
  });

  it('behåller fokus på enheten som väljs med tangentbordet', async () => {
    signInAs('Ruttansvarig');
    respondByPath(routeManagerAnswers);
    const user = userEvent.setup();
    renderAt('/');
    const units = await screen.findByRole('navigation', { name: 'Enheter på rutten' });
    const gothenburgLink = await within(units).findByRole('link', { name: 'Terminal Göteborg' });

    gothenburgLink.focus();
    await user.keyboard('{Enter}');

    await screen.findByRole('heading', { level: 1, name: 'Terminal Göteborg' });
    expect(within(units).getByRole('link', { name: 'Terminal Göteborg' })).toHaveFocus();
  });

  it('säger att rutten saknar fartyg när listan med fartyg är tom', async () => {
    signInAs('Ruttansvarig');
    respondByPath({ ...routeManagerAnswers, '/api/ships': () => jsonResponse(200, []) });

    renderAt('/');

    expect(await screen.findByText('Det finns inga fartyg på rutten.')).toBeVisible();
    expect(screen.queryByText('Inga öppna problem på enheten.')).not.toBeInTheDocument();
  });

  it('visar ett fel med ett Försök igen när fartyg och terminaler inte går att hämta, och hämtar om allt', async () => {
    signInAs('Ruttansvarig');
    let failing = true;
    const failOrAnswer = (answer: () => Response) => () =>
      failing ? jsonResponse(500, { status: 500 }, 'application/problem+json') : answer();
    respondByPath({
      ...routeManagerAnswers,
      '/api/ships': failOrAnswer(routeManagerAnswers['/api/ships']),
      '/api/terminals': failOrAnswer(routeManagerAnswers['/api/terminals']),
      '/api/problems?shipId=1': failOrAnswer(routeManagerAnswers['/api/problems?shipId=1']),
    });
    const user = userEvent.setup();
    renderAt('/?shipId=1');

    expect(await screen.findByRole('button', { name: 'Försök igen' })).toBeVisible();
    expect(screen.getAllByRole('alert')).toHaveLength(1);
    expect(screen.getAllByRole('button', { name: 'Försök igen' })).toHaveLength(1);

    failing = false;
    await user.click(screen.getByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'M/S Nordvind' })).toBeVisible();
    expect(problemRows()).toHaveLength(3);
    expect(screen.getByRole('link', { name: 'Terminal Göteborg' })).toBeVisible();
  });

  it('visar 404 som ett fel när enheten i adressen inte finns', async () => {
    signInAs('Ruttansvarig');
    respondByPath({
      ...routeManagerAnswers,
      '/api/problems?shipId=999': () =>
        jsonResponse(404, { status: 404 }, 'application/problem+json'),
    });

    renderAt('/?shipId=999');

    expect(await screen.findByRole('alert')).toHaveTextContent('Det du söker finns inte.');
    expect(screen.getByRole('navigation', { name: 'Enheter på rutten' })).toBeVisible();
  });
});
