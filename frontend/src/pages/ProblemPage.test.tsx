import { screen, within } from '@testing-library/react';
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
  reportedDeparture: {
    id: 12,
    code: 'AVG-261209-N1',
    from: 'Göteborg',
    to: 'Frederikshavn',
    departsAt: '2026-12-09T13:00:00Z',
  },
  resolvedDeparture: null,
  category: 'Cabin',
  location: 'Hytt 412',
  severity: 'Medium',
  description: 'Trasig läslampa',
  status: 'Open',
  closingNote: null,
  assigneeName: null,
  createdByName: 'Malin Lind',
  createdAt: '2026-12-09T13:32:00Z',
  closedByName: null,
  closedAt: null,
  canEdit: true,
};

const changed = {
  ...problem,
  category: 'TechnologyAndWifi',
  location: 'Hytt 414',
  severity: 'High',
  description: 'Ingen ström i hytten',
};

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

type Answer = Response | (() => Response | Promise<Response>);

// GET answers with the problems in turn, the last one again for any later GET. PUT answers with save.
function serve({ get, save }: { get: Answer[]; save?: Answer }) {
  let gets = 0;
  const fetchMock = vi.fn((_url: string, init?: RequestInit) => {
    const answer = init?.method === 'PUT' ? save : get[Math.min(gets++, get.length - 1)];
    if (!answer) return Promise.resolve(new Response(null, { status: 204 }));
    return Promise.resolve(typeof answer === 'function' ? answer() : answer.clone());
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function putCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return fetchMock.mock.calls.filter(
    ([, init]) => (init as RequestInit | undefined)?.method === 'PUT',
  );
}

function getCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return fetchMock.mock.calls.filter(
    ([, init]) => ((init as RequestInit | undefined)?.method ?? 'GET') === 'GET',
  );
}

async function openAs(role: Role) {
  signInAs(role);
  renderAt(`/problems/${id}`);
  await screen.findByRole('textbox', { name: 'Plats' });
}

function fieldsOf() {
  return [
    ...screen.getAllByRole('radio'),
    screen.getByRole('textbox', { name: 'Plats' }),
    screen.getByRole('textbox', { name: 'Beskrivning' }),
  ];
}

describe('Problem (V-4)', () => {
  it('visar problemet i formuläret och var och när det loggades', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAs('Personal');

    expect(screen.getByRole('heading', { level: 1, name: 'Problem' })).toBeInTheDocument();
    expect(screen.getByRole('radio', { name: 'Hytt' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Medel' })).toBeChecked();
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 412');
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveValue('Trasig läslampa');
    expect(
      screen.getByText(
        'Loggat 9 dec. 14:32 av Malin Lind på M/S Nordvind, avgången 9 dec. 14:00 från Göteborg till Frederikshavn.',
      ),
    ).toBeInTheDocument();
  });

  it('AK-1.3.1: skaparen ändrar beskrivning, kategori, plats och svårighetsgrad och sparar', async () => {
    const fetchMock = serve({
      get: [jsonResponse(200, problem)],
      save: jsonResponse(200, changed),
    });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('radio', { name: 'Teknik/wifi' }));
    await user.clear(screen.getByRole('textbox', { name: 'Plats' }));
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), '  Hytt 414 ');
    await user.click(screen.getByRole('radio', { name: 'Hög' }));
    await user.clear(screen.getByRole('textbox', { name: 'Beskrivning' }));
    await user.type(screen.getByRole('textbox', { name: 'Beskrivning' }), 'Ingen ström i hytten');
    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Ändringarna är sparade.');
    const [[url, init]] = putCalls(fetchMock) as [[string, RequestInit]];
    expect(url).toBe(`http://localhost:5080/api/problems/${id}`);
    expect(JSON.parse(init.body as string)).toEqual({
      category: 'TechnologyAndWifi',
      location: 'Hytt 414',
      severity: 'High',
      description: 'Ingen ström i hytten',
    });
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 414');
  });

  it('AK-1.3.4: formuläret är skrivskyddat och saknar Spara när användaren inte får ändra', async () => {
    serve({ get: [jsonResponse(200, { ...problem, canEdit: false })] });

    await openAs('Personal');

    for (const field of fieldsOf()) expect(field).toBeDisabled();
    expect(screen.queryByRole('button', { name: 'Spara ändringar' })).not.toBeInTheDocument();
    expect(screen.getByText('Bara skiftledaren kan ändra problemet nu.')).toBeInTheDocument();
  });

  it.each([
    ['AK-1.3.2', 'Terminal'],
    ['AK-1.3.3', 'Ship'],
  ] as const)(
    '%s: ett nekat sparande när skiftet har slutat säger att bara skiftledaren får ändra och låser formuläret',
    async (_criterion, unitType) => {
      const onUnit = {
        ...problem,
        unitType,
        reportedDeparture: unitType === 'Ship' ? problem.reportedDeparture : null,
      };
      serve({
        get: [jsonResponse(200, onUnit), jsonResponse(200, { ...onUnit, canEdit: false })],
        save: problemDetails(403, { title: 'Bara skiftledaren får ändra problemet nu.' }),
      });
      const user = userEvent.setup();
      await openAs('Personal');

      await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

      expect(await screen.findByRole('alert')).toHaveTextContent(
        'Bara skiftledaren får ändra problemet nu.',
      );
      expect(
        await screen.findByText('Bara skiftledaren kan ändra problemet nu.'),
      ).toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Spara ändringar' })).not.toBeInTheDocument();
      for (const field of fieldsOf()) expect(field).toBeDisabled();
    },
  );

  it('AK-1.3.5: skiftledaren kan ändra och når Stäng problem', async () => {
    serve({ get: [jsonResponse(200, { ...problem, createdByName: 'Sara Ek' })] });

    await openAs('Skiftledare');

    for (const field of fieldsOf()) expect(field).toBeEnabled();
    expect(screen.getByRole('button', { name: 'Spara ändringar' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Stäng problem' })).toHaveAttribute(
      'href',
      `/problems/${id}/close`,
    );
  });

  it('visar inte Stäng problem för Personal', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAs('Personal');

    expect(screen.queryByRole('link', { name: 'Stäng problem' })).not.toBeInTheDocument();
  });

  it('Ruttansvarig ser problemet i läsläge', async () => {
    serve({ get: [jsonResponse(200, { ...problem, canEdit: false })] });

    await openAs('Ruttansvarig');

    for (const field of fieldsOf()) expect(field).toBeDisabled();
    expect(screen.getByText('Läsläge: du kan inte ändra problem.')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Stäng problem' })).not.toBeInTheDocument();
  });

  it('sparar inte en tom plats och visar felet vid fältet', async () => {
    const fetchMock = serve({ get: [jsonResponse(200, problem)] });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.clear(screen.getByRole('textbox', { name: 'Plats' }));
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), '   ');
    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(screen.getByText('Fyll i plats.')).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveFocus();
    expect(putCalls(fetchMock)).toHaveLength(0);
  });

  it('visar API:ts valideringsfel vid fältet', async () => {
    serve({
      get: [jsonResponse(200, problem)],
      save: problemDetails(400, {
        errors: { Description: ['The Description field is required.'] },
      }),
    });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(await screen.findByText('Skriv en kort beskrivning.')).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
  });

  it.each([
    [404, 'Problemet finns inte längre bland de öppna problemen.'],
    [500, 'Det gick inte att spara ändringarna.'],
  ])('visar ett begripligt fel när sparandet får %i', async (status, message) => {
    serve({ get: [jsonResponse(200, problem)], save: problemDetails(status) });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(message);
  });

  it('visar ett fel när servern inte nås vid sparandet', async () => {
    serve({
      get: [jsonResponse(200, problem)],
      save: () => Promise.reject(new TypeError('offline')),
    });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');
  });

  it('visar att problemet inte hittades när det inte finns på enheten', async () => {
    serve({ get: [problemDetails(404)] });
    signInAs('Personal');

    renderAt(`/problems/${id}`);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Problemet hittades inte.');
    expect(within(alert).queryByRole('button', { name: 'Försök igen' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till översikten' })).toHaveAttribute('href', '/');
  });

  it('visar ett fel med Försök igen när problemet inte kan hämtas', async () => {
    serve({ get: [problemDetails(500), jsonResponse(200, problem)] });
    const user = userEvent.setup();
    signInAs('Personal');
    renderAt(`/problems/${id}`);

    await user.click(await screen.findByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 412');
  });

  it('AK-1.3.5: skiftledaren ändrar en kollegas problem och sparar', async () => {
    const fetchMock = serve({
      get: [jsonResponse(200, { ...problem, createdByName: 'Sara Ek' })],
      save: jsonResponse(200, { ...changed, createdByName: 'Sara Ek' }),
    });
    const user = userEvent.setup();
    await openAs('Skiftledare');

    await user.click(screen.getByRole('radio', { name: 'Hög' }));
    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    expect(await screen.findByRole('status')).toHaveTextContent('Ändringarna är sparade.');
    const [[url, init]] = putCalls(fetchMock) as [[string, RequestInit]];
    expect(url).toBe(`http://localhost:5080/api/problems/${id}`);
    expect(JSON.parse(init.body as string)).toEqual({
      category: 'Cabin',
      location: 'Hytt 412',
      severity: 'High',
      description: 'Trasig läslampa',
    });
  });

  it('visar problemets egna värden, inte det osparade, när ett nekat sparande låser formuläret', async () => {
    serve({
      get: [jsonResponse(200, problem), jsonResponse(200, { ...problem, canEdit: false })],
      save: problemDetails(403),
    });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.clear(screen.getByRole('textbox', { name: 'Plats' }));
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), 'Hytt 999');
    await user.click(screen.getByRole('radio', { name: 'Hög' }));
    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    await screen.findByText('Bara skiftledaren kan ändra problemet nu.');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 412');
    expect(screen.getByRole('radio', { name: 'Medel' })).toBeChecked();
  });

  it('säger att ändringen inte sparades och låser formuläret när problemet har stängts under tiden', async () => {
    const fetchMock = serve({ get: [jsonResponse(200, problem)], save: problemDetails(404) });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.clear(screen.getByRole('textbox', { name: 'Plats' }));
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), 'Hytt 999');
    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      'Problemet finns inte längre bland de öppna problemen. Det kan ha stängts. Ändringen sparades inte.',
    );
    expect(alert).toHaveFocus();
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 412');
    for (const field of fieldsOf()) expect(field).toBeDisabled();
    expect(screen.queryByRole('button', { name: 'Spara ändringar' })).not.toBeInTheDocument();
    expect(getCalls(fetchMock)).toHaveLength(1);
  });

  it('läser inte om problemet när sparandet får 500', async () => {
    const fetchMock = serve({ get: [jsonResponse(200, problem)], save: problemDetails(500) });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));

    await screen.findByRole('alert');
    expect(getCalls(fetchMock)).toHaveLength(1);
  });

  it('tar bort Ändringarna är sparade när användaren ändrar igen', async () => {
    serve({ get: [jsonResponse(200, problem)], save: jsonResponse(200, problem) });
    const user = userEvent.setup();
    await openAs('Personal');

    await user.click(screen.getByRole('button', { name: 'Spara ändringar' }));
    await screen.findByRole('status');
    await user.type(screen.getByRole('textbox', { name: 'Beskrivning' }), ' igen');

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('förklarar stjärnan när formuläret går att ändra, som i V-3', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAs('Personal');

    expect(screen.getByText('Fält med * måste fyllas i.')).toBeInTheDocument();
  });

  it('visar inte stjärnor, tips eller säkerhetsnotisen i läsläget', async () => {
    serve({ get: [jsonResponse(200, { ...problem, canEdit: false })] });

    await openAs('Personal');

    expect(screen.queryByText('*')).not.toBeInTheDocument();
    expect(screen.queryByText(/måste fyllas i/)).not.toBeInTheDocument();
    expect(screen.queryByText(/säkerhetsrapportering/i)).not.toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: 'Plats' })).not.toHaveAccessibleDescription();
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).not.toHaveAccessibleDescription();
  });

  it('säger inte "på din enhet" när problemet inte hittas, eftersom Ruttansvarig inte har någon', async () => {
    serve({ get: [problemDetails(404)] });
    signInAs('Ruttansvarig');

    renderAt(`/problems/${id}`);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Problemet hittades inte.');
    expect(alert).not.toHaveTextContent('din enhet');
  });
});
