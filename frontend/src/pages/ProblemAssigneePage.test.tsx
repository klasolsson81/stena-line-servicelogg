import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { Role } from '../auth/session';
import { signInAs } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';

const id = '7c9e6679-7425-40de-944b-e07fc1f90ae7';

// The answer from the API, as ProblemDto in the backend.
const problem = {
  id,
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

const assigned = { ...problem, assigneeName: 'Tekniker – Jonas' };

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

type Answer = Response | (() => Response);

function answer(value: Answer) {
  return Promise.resolve(typeof value === 'function' ? value() : value.clone());
}

// GET /api/problems/{id} answers with the problem, PUT .../assignee with save and PUT /api/problems/{id}
// with update.
function serve({ get, save, update }: { get: Answer; save?: Answer; update?: Answer }) {
  const fetchMock = vi.fn((url: string, init?: RequestInit) => {
    const { pathname } = new URL(url);
    if (init?.method === 'PUT' && pathname === `/api/problems/${id}/assignee` && save) {
      return answer(save);
    }
    if (init?.method === 'PUT' && pathname === `/api/problems/${id}` && update) {
      return answer(update);
    }
    if ((init?.method ?? 'GET') === 'GET' && pathname === `/api/problems/${id}`) {
      return answer(get);
    }
    return Promise.reject(new Error(`Unexpected call: ${init?.method ?? 'GET'} ${url}`));
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function assignCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return (fetchMock.mock.calls as [string, RequestInit | undefined][]).filter(
    ([, init]) => init?.method === 'PUT',
  );
}

async function openAs(role: Role) {
  signInAs(role);
  renderAt(`/problems/${id}`);
  await screen.findByRole('textbox', { name: 'Plats' });
}

describe('Problem (V-4): ansvarig person (US-2.4)', () => {
  it('AK-2.4.1: skiftledaren anger en ansvarig i fritext och sparar, och problemet förblir öppet', async () => {
    const fetchMock = serve({ get: jsonResponse(200, problem), save: jsonResponse(200, assigned) });
    const user = userEvent.setup();
    await openAs('Skiftledare');
    expect(screen.getByRole('region', { name: 'Ansvarig' })).toHaveTextContent('Ingen tilldelad');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), '  Tekniker – Jonas ');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Tekniker – Jonas är ansvarig.');
    const [[url, init]] = assignCalls(fetchMock) as [[string, RequestInit]];
    expect(url).toBe(`http://localhost:5080/api/problems/${id}/assignee`);
    expect(JSON.parse(init.body as string)).toEqual({ assigneeName: 'Tekniker – Jonas' });
    expect(screen.getByRole('region', { name: 'Ansvarig' })).toHaveTextContent('Tekniker – Jonas');
    // The status does not change: the problem can still be corrected and closed.
    expect(screen.getByRole('textbox', { name: 'Plats' })).toBeEnabled();
    expect(screen.getByRole('link', { name: 'Stäng problem' })).toBeInTheDocument();
  });

  it('AK-2.4.1: visar den ansvariga för Personal, som inte kan ändra den', async () => {
    serve({ get: jsonResponse(200, { ...assigned, canEdit: false }) });

    await openAs('Personal');

    expect(screen.getByRole('region', { name: 'Ansvarig' })).toHaveTextContent('Tekniker – Jonas');
    expect(screen.queryByRole('button', { name: /Tilldela|Byt ansvarig/ })).not.toBeInTheDocument();
  });

  it('AK-2.4.1: Ruttansvarig ser den ansvariga i läsläge, utan knapp för att ändra', async () => {
    serve({ get: jsonResponse(200, { ...assigned, canEdit: false }) });

    await openAs('Ruttansvarig');

    expect(screen.getByRole('region', { name: 'Ansvarig' })).toHaveTextContent('Tekniker – Jonas');
    expect(screen.queryByRole('button', { name: /Tilldela|Byt ansvarig/ })).not.toBeInTheDocument();
  });

  it('AK-2.4.1: skiftledaren kan byta en ansvarig som redan finns', async () => {
    const fetchMock = serve({
      get: jsonResponse(200, assigned),
      save: jsonResponse(200, { ...assigned, assigneeName: 'Tekniker – Nils' }),
    });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Byt ansvarig' }));
    const field = screen.getByRole('textbox', { name: 'Tilldela till' });
    expect(field).toHaveValue('Tekniker – Jonas');
    await user.clear(field);
    await user.type(field, 'Tekniker – Nils');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Tekniker – Nils är ansvarig.');
    expect(assignCalls(fetchMock)).toHaveLength(1);
  });

  it('visar inte formuläret för Personal, och skiftledaren öppnar det först med Tilldela', async () => {
    serve({ get: jsonResponse(200, problem) });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    expect(screen.queryByRole('textbox', { name: 'Tilldela till' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    expect(screen.getByRole('textbox', { name: 'Tilldela till' })).toHaveFocus();
    await user.click(screen.getByRole('button', { name: 'Avbryt' }));

    expect(screen.queryByRole('textbox', { name: 'Tilldela till' })).not.toBeInTheDocument();
  });

  it('sparar inte ett tomt namn och markerar fältet', async () => {
    const fetchMock = serve({ get: jsonResponse(200, problem) });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), '   ');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    const field = screen.getByRole('textbox', { name: 'Tilldela till' });
    expect(field).toHaveAttribute('aria-invalid', 'true');
    expect(field).toHaveAccessibleDescription(/Skriv vem som är ansvarig\./);
    expect(field).toHaveFocus();
    expect(assignCalls(fetchMock)).toHaveLength(0);
  });

  it('visar API:ts valideringsfel vid fältet', async () => {
    serve({
      get: jsonResponse(200, problem),
      save: problemDetails(400, { errors: { AssigneeName: ['Too long.'] } }),
    });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), 'Jonas');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(screen.getByRole('textbox', { name: 'Tilldela till' })).toHaveAttribute(
      'aria-invalid',
      'true',
    );
  });

  it('säger att den ansvariga inte sparades när problemet har stängts under tiden', async () => {
    serve({ get: jsonResponse(200, problem), save: problemDetails(404) });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), 'Jonas');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Problemet finns inte längre bland de öppna problemen.',
    );
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Tilldela' })).toBeNull());
  });

  it('visar att problemet inte finns när tilldelningen ger 404, eftersom API:t då svarar 404 också på omläsningen', async () => {
    // A closed problem gives 404 for a shift leader too (docs/06), so the new read ends in the same view
    // as a problem that is not found, and Stäng problem and the form go with the rest of the view.
    let reads = 0;
    serve({
      get: () => (reads++ === 0 ? jsonResponse(200, problem) : problemDetails(404)),
      save: problemDetails(404),
    });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), 'Jonas');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Problemet hittades inte.');
    expect(screen.getByRole('link', { name: 'Till översikten' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Stäng problem' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Spara ändringar' })).not.toBeInTheDocument();
    expect(screen.queryByRole('textbox', { name: 'Plats' })).not.toBeInTheDocument();
  });

  it('har ett enda kvitto i taget: att spara problemet tar bort kvittot för ansvarig, och tvärtom', async () => {
    serve({
      get: jsonResponse(200, problem),
      save: jsonResponse(200, assigned),
      update: jsonResponse(200, assigned),
    });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('button', { name: 'Tilldela' }));
    await user.type(screen.getByRole('textbox', { name: 'Tilldela till' }), 'Tekniker – Jonas');
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));
    expect(await screen.findByText('Tekniker – Jonas är ansvarig.')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));
    expect(await screen.findByText('Ändringarna är sparade.')).toBeInTheDocument();
    expect(screen.queryByText('Tekniker – Jonas är ansvarig.')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Byt ansvarig' }));
    await user.click(screen.getByRole('button', { name: 'Spara ansvarig' }));
    expect(await screen.findByText('Tekniker – Jonas är ansvarig.')).toBeInTheDocument();
    expect(screen.queryByText('Ändringarna är sparade.')).not.toBeInTheDocument();
  });
});

const overview = {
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
  problems: [assigned, { ...problem, id: 'other', location: 'Hytt 412' }],
};

describe('Översikt (V-2): ansvarig person (US-2.4)', () => {
  it('AK-2.4.1: visar den ansvariga på problemets rad', async () => {
    // The overview also asks for the handover note, which has none (204).
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string) =>
        Promise.resolve(
          new URL(url).pathname === '/api/problems'
            ? jsonResponse(200, overview)
            : new Response(null, { status: 204 }),
        ),
      ),
    );
    signInAs('Personal');
    renderAt('/');

    const rows = await screen.findAllByRole('link', { name: /Hytt/ });

    expect(rows[0]).toHaveTextContent('Ansvarig: Tekniker – Jonas');
    expect(rows[1]).not.toHaveTextContent('Ansvarig');
  });
});
