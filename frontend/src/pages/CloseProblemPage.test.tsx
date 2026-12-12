import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { createQueryClient } from '../lib/queryClient';
import { openProblemsKey } from '../problems/openProblems';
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
  category: 'TechnologyAndWifi',
  location: 'Hytt 412',
  severity: 'High',
  description: 'Ingen ström i hytten',
  status: 'Open',
  closingNote: null,
  assigneeName: null,
  createdByName: 'Malin Lind',
  createdAt: '2026-12-09T13:32:00Z',
  closedByName: null,
  closedAt: null,
  canEdit: true,
};

const closed = {
  ...problem,
  status: 'Fixed',
  closingNote: 'Bytt trasig säkring',
  closedByName: 'Henrik Berg',
  closedAt: '2026-12-09T15:00:00Z',
  canEdit: false,
};

// GET /api/problems for the overview after the closing, with the unit's open problems.
function overview(problems: object[]) {
  return {
    unitType: 'Ship',
    unitId: 1,
    unitName: 'M/S Nordvind',
    currentDeparture: null,
    problems,
  };
}

function isListRequest(url: string) {
  return new URL(url).pathname === '/api/problems';
}

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

type Answer = Response | (() => Response | Promise<Response>);

// GET answers with the problems in turn, the last one again for any later GET. POST answers with close,
// and the overview's list with list.
function serve({
  get,
  close,
  list = () => jsonResponse(200, overview([])),
}: {
  get: Answer[];
  close?: Answer;
  list?: Answer;
}) {
  let gets = 0;
  const fetchMock = vi.fn((url: string, init?: RequestInit) => {
    const answer =
      init?.method === 'POST'
        ? close
        : isListRequest(url)
          ? list
          : get[Math.min(gets++, get.length - 1)];
    if (!answer) return Promise.resolve(new Response(null, { status: 204 }));
    return Promise.resolve(typeof answer === 'function' ? answer() : answer.clone());
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function postCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return fetchMock.mock.calls.filter(
    ([, init]) => (init as RequestInit | undefined)?.method === 'POST',
  ) as [string, RequestInit][];
}

async function openAsShiftLeader() {
  signInAs('Skiftledare');
  const router = renderAt(`/problems/${id}/close`);
  await screen.findByRole('textbox', { name: 'Stängningsnotering' });
  return router;
}

const note = () => screen.getByRole('textbox', { name: 'Stängningsnotering' });
const closeButton = () => screen.getByRole('button', { name: 'Stäng problem' });

describe('Stäng problem (V-5)', () => {
  it('visar problemet som stängs, med Åtgärdad förvald och en tom notering', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAsShiftLeader();

    expect(screen.getByRole('heading', { level: 1, name: 'Stäng problem' })).toBeInTheDocument();
    expect(screen.getByText('Hytt 412')).toBeInTheDocument();
    expect(screen.getByText('Ingen ström i hytten')).toBeInTheDocument();
    expect(screen.getByText('Teknik/wifi · 9 dec. 14:32 · Malin Lind')).toBeInTheDocument();
    expect(screen.getByRole('radio', { name: 'Åtgärdad' })).toBeChecked();
    expect(screen.getByRole('radio', { name: 'Kan inte åtgärdas ombord' })).not.toBeChecked();
    expect(note()).toHaveValue('');
    expect(note()).toBeRequired();
    expect(note()).toHaveAttribute('maxLength', '500');
    expect(note()).toHaveAccessibleDescription('Skriv kort vad som gjordes.');
    expect(
      screen.getByText(
        'Problemet arkiveras och går att söka fram. Inget raderas. Ditt namn och tiden sparas.',
      ),
    ).toBeInTheDocument();
  });

  it('förklarar stjärnan vid fälten som måste fyllas i', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAsShiftLeader();

    expect(screen.getByText('Fält med * måste fyllas i.')).toBeInTheDocument();
  });

  it('beskriver de två lägena med vad de betyder', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAsShiftLeader();

    expect(screen.getByRole('radio', { name: 'Åtgärdad' })).toHaveAccessibleDescription(
      'Felet är åtgärdat.',
    );
    expect(
      screen.getByRole('radio', { name: 'Kan inte åtgärdas ombord' }),
    ).toHaveAccessibleDescription('Felet måste åtgärdas i land. Problemet stängs här.');
  });

  it('flyttar fokus till rubriken när V-5 öppnas', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAsShiftLeader();

    expect(screen.getByRole('heading', { level: 1, name: 'Stäng problem' })).toHaveFocus();
  });

  // From V-4 it takes 1 tap plus the note: Stäng problem. From V-2 it is 3: the problem, Stäng problem
  // in V-4 and Stäng problem here.
  it('AK-2.1.1: stänger som Åtgärdad med noteringen, utan blanksteg runt texten, på ett tryck', async () => {
    const fetchMock = serve({
      get: [jsonResponse(200, problem)],
      close: jsonResponse(200, closed),
    });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.type(note(), '  Bytt trasig säkring ');
    await user.click(closeButton());

    await screen.findByRole('status');
    const [[url, init]] = postCalls(fetchMock);
    expect(url).toBe(`http://localhost:5080/api/problems/${id}/close`);
    expect(JSON.parse(init.body as string)).toEqual({
      status: 'Fixed',
      closingNote: 'Bytt trasig säkring',
    });
  });

  it('AK-2.1.1: går till översikten med kvittensen att problemet är stängt och arkiverat', async () => {
    serve({ get: [jsonResponse(200, problem)], close: jsonResponse(200, closed) });
    const user = userEvent.setup();
    const router = await openAsShiftLeader();

    await user.type(note(), 'Bytt trasig säkring');
    await user.click(closeButton());

    const receipt = await screen.findByRole('status');
    expect(router.state.location.pathname).toBe('/');
    expect(receipt).toHaveTextContent('Problemet är stängt och arkiverat.');
    expect(receipt).toHaveTextContent('Teknik/wifi, Hytt 412.');
    expect(receipt).toHaveTextContent('Åtgärdad: Bytt trasig säkring');
    expect(receipt).toHaveFocus();
  });

  it('AK-2.1.1: hämtar om listan i V-2, så att det stängda problemet inte står kvar där', async () => {
    let answerList: (response: Response) => void = () => {};
    serve({
      get: [jsonResponse(200, problem)],
      close: jsonResponse(200, closed),
      list: () =>
        new Promise<Response>((resolve) => {
          answerList = resolve;
        }),
    });
    // The overview was opened before V-5, so its list with the problem is in the cache.
    const queryClient = createQueryClient();
    queryClient.setQueryData([...openProblemsKey, ''], overview([problem]));
    signInAs('Skiftledare');
    renderAt(`/problems/${id}/close`, queryClient);
    const user = userEvent.setup();

    await user.type(
      await screen.findByRole('textbox', { name: 'Stängningsnotering' }),
      'Bytt trasig säkring',
    );
    await user.click(closeButton());

    await screen.findByText('Problemet är stängt och arkiverat.');
    expect(screen.queryByRole('list', { name: /Öppna problem/ })).not.toBeInTheDocument();

    answerList(jsonResponse(200, overview([])));
    expect(await screen.findByText('Inga öppna problem på enheten.')).toBeVisible();
  });

  it('AK-2.1.2: stänger som Kan inte åtgärdas ombord', async () => {
    const fetchMock = serve({
      get: [jsonResponse(200, problem)],
      close: jsonResponse(200, {
        ...closed,
        status: 'CannotBeFixedOnboard',
        closingNote: 'Kräver extern elektriker',
      }),
    });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.click(screen.getByRole('radio', { name: 'Kan inte åtgärdas ombord' }));
    await user.type(note(), 'Kräver extern elektriker');
    await user.click(closeButton());

    expect(await screen.findByRole('status')).toHaveTextContent(
      'Kan inte åtgärdas ombord: Kräver extern elektriker',
    );
    const [[, init]] = postCalls(fetchMock);
    expect(JSON.parse(init.body as string)).toEqual({
      status: 'CannotBeFixedOnboard',
      closingNote: 'Kräver extern elektriker',
    });
  });

  it.each(['', '   '])(
    'AK-2.1.3: stänger inte med noteringen "%s" och visar felet vid fältet',
    async (text) => {
      const fetchMock = serve({ get: [jsonResponse(200, problem)] });
      const user = userEvent.setup();
      await openAsShiftLeader();

      if (text) await user.type(note(), text);
      await user.click(closeButton());

      expect(screen.getByText('Skriv en kort notering för att stänga.')).toBeInTheDocument();
      expect(note()).toHaveAttribute('aria-invalid', 'true');
      expect(note()).toHaveFocus();
      expect(postCalls(fetchMock)).toHaveLength(0);
    },
  );

  it('AK-2.1.3: visar API:ts 400 vid noteringen', async () => {
    serve({
      get: [jsonResponse(200, problem)],
      close: problemDetails(400, {
        errors: { ClosingNote: ['The ClosingNote field is required.'] },
      }),
    });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.type(note(), 'Bytt trasig säkring');
    await user.click(closeButton());

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(screen.getByText('Skriv en kort notering för att stänga.')).toBeInTheDocument();
  });

  it.each([
    [403, 'Problemet stängdes inte. Bara skiftledaren får stänga problem.'],
    [404, 'Problemet finns inte längre bland de öppna problemen. Det kan redan ha stängts.'],
    [409, 'Fartyget har ingen pågående avgång. Problemet stängdes inte.'],
    [500, 'Det gick inte att stänga problemet.'],
  ])(
    'visar ett begripligt fel och behåller noteringen när stängningen får %i',
    async (status, message) => {
      serve({ get: [jsonResponse(200, problem)], close: problemDetails(status) });
      const user = userEvent.setup();
      await openAsShiftLeader();

      await user.type(note(), 'Bytt trasig säkring');
      await user.click(closeButton());

      const alert = await screen.findByRole('alert');
      expect(alert).toHaveTextContent(message);
      expect(alert).toHaveFocus();
      expect(note()).toHaveValue('Bytt trasig säkring');
    },
  );

  it('låser formuläret och leder till översikten när problemet har stängts under tiden', async () => {
    serve({ get: [jsonResponse(200, problem)], close: problemDetails(404) });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.type(note(), 'Bytt trasig säkring');
    await user.click(closeButton());

    expect(await screen.findByRole('alert')).toHaveFocus();
    expect(note()).toBeDisabled();
    for (const radio of screen.getAllByRole('radio')) expect(radio).toBeDisabled();
    expect(screen.queryByRole('button', { name: 'Stäng problem' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till översikten' })).toHaveAttribute('href', '/');
  });

  it('visar ett fel när servern inte nås vid stängningen', async () => {
    serve({
      get: [jsonResponse(200, problem)],
      close: () => Promise.reject(new TypeError('offline')),
    });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.type(note(), 'Bytt trasig säkring');
    await user.click(closeButton());

    expect(await screen.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');
  });

  it('stänger bara en gång när Stäng problem trycks två gånger', async () => {
    const fetchMock = serve({
      get: [jsonResponse(200, problem)],
      close: () => new Promise<Response>(() => {}),
    });
    const user = userEvent.setup();
    await openAsShiftLeader();

    await user.type(note(), 'Bytt trasig säkring');
    await user.dblClick(closeButton());

    expect(screen.getByRole('button', { name: 'Stänger …' })).toHaveAttribute(
      'aria-disabled',
      'true',
    );
    expect(postCalls(fetchMock)).toHaveLength(1);
  });

  it('Avbryt leder tillbaka till problemet', async () => {
    serve({ get: [jsonResponse(200, problem)] });

    await openAsShiftLeader();

    expect(screen.getByRole('link', { name: 'Avbryt' })).toHaveAttribute('href', `/problems/${id}`);
  });

  it('visar att problemet inte hittades när det inte är öppet på enheten', async () => {
    serve({ get: [problemDetails(404)] });
    signInAs('Skiftledare');

    renderAt(`/problems/${id}/close`);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Problemet hittades inte.');
    expect(within(alert).queryByRole('button', { name: 'Försök igen' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till översikten' })).toHaveAttribute('href', '/');
    expect(screen.queryByRole('button', { name: 'Stäng problem' })).not.toBeInTheDocument();
  });

  it('visar ett fel med Försök igen när problemet inte kan hämtas', async () => {
    serve({ get: [problemDetails(500), jsonResponse(200, problem)] });
    const user = userEvent.setup();
    signInAs('Skiftledare');
    renderAt(`/problems/${id}/close`);

    await user.click(await screen.findByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByRole('textbox', { name: 'Stängningsnotering' })).toBeInTheDocument();
  });
});
