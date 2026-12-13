import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { getSession } from '../auth/session';
import { signInAs } from '../test/accounts';
import { jsonResponse, neverResponds } from '../test/http';
import { renderAt } from '../test/renderAt';

interface Answers {
  category?: string;
  location?: string;
  severity?: string;
  description?: string;
}

// The example in AK-1.1.1.
const cabin: Answers = {
  category: 'Hytt',
  location: 'Hytt 412',
  severity: 'Medel',
  description: 'Trasig läslampa',
};

// The answer from the API, as ProblemDto in the backend.
const savedOnShip = {
  id: '7c9e6679-7425-40de-944b-e07fc1f90ae7',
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
};

const savedOnTerminal = {
  ...savedOnShip,
  unitType: 'Terminal',
  unitId: 2,
  unitName: 'Terminal Göteborg',
  reportedDeparture: null,
};

// After a save the overview asks GET /api/problems for the unit's open problems (US-1.2). It gets the
// unit without problems, and its name becomes the overview's heading.
const overviewHeading = 'M/S Nordvind';

function emptyOverview() {
  return jsonResponse(200, {
    unitType: 'Ship',
    unitId: 1,
    unitName: overviewHeading,
    currentDeparture: null,
    problems: [],
  });
}

function isListRequest(url: string, init?: RequestInit) {
  return url.endsWith('/api/problems') && init?.method === 'GET';
}

// The question about a similar problem (UC-1.A3) is asked while the form is filled in. These tests are about the
// save, so it is answered with no similar problem. LogProblemSimilarPage.test.tsx tests the warning.
function isSimilarRequest(url: string, init?: RequestInit) {
  return url.includes('/api/problems/similar') && (init?.method ?? 'GET') === 'GET';
}

function noSimilarProblems() {
  return jsonResponse(200, []);
}

function postCalls(fetchMock: ReturnType<typeof vi.fn>) {
  return fetchMock.mock.calls.filter(([, init]) => (init as RequestInit).method === 'POST');
}

// Every call but the overview's list gets the response.
function respondWith(response: Response) {
  const fetchMock = vi.fn((url: string, init?: RequestInit) =>
    Promise.resolve(
      isListRequest(url, init)
        ? emptyOverview()
        : isSimilarRequest(url, init)
          ? noSimilarProblems()
          : response,
    ),
  );
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

async function openForm() {
  renderAt('/problems/new');
  await screen.findByRole('heading', { level: 1, name: 'Logga problem' });
}

async function fillIn(user: UserEvent, answers: Answers = cabin) {
  if (answers.category) await user.click(screen.getByRole('radio', { name: answers.category }));
  if (answers.location)
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), answers.location);
  if (answers.severity) await user.click(screen.getByRole('radio', { name: answers.severity }));
  if (answers.description) {
    await user.type(screen.getByRole('textbox', { name: 'Beskrivning' }), answers.description);
  }
}

// V-3 has a live region of its own, so the receipt is the status that is there once V-3 has been left.
async function findReceipt() {
  await waitFor(() =>
    expect(
      screen.queryByRole('heading', { level: 1, name: 'Logga problem' }),
    ).not.toBeInTheDocument(),
  );
  return screen.findByRole('status');
}

async function save(user: UserEvent) {
  await user.click(screen.getByRole('button', { name: 'Spara problem' }));
}

// POST /api/problems answers with the problem, and Logga ut's call with 204.
function respondToSaveWith(response: () => Response) {
  vi.stubGlobal(
    'fetch',
    vi.fn((url: string, init?: RequestInit) => {
      if (isListRequest(url, init)) return Promise.resolve(emptyOverview());
      if (isSimilarRequest(url, init)) return Promise.resolve(noSimilarProblems());
      return Promise.resolve(
        url.endsWith('/api/problems') ? response() : new Response(null, { status: 204 }),
      );
    }),
  );
}

// The answer to POST /api/problems comes when the test calls respond, for example after the user
// has left V-3.
function answerSaveLater() {
  let respond: (response: Response) => void = () => undefined;
  vi.stubGlobal(
    'fetch',
    vi.fn((url: string, init?: RequestInit) => {
      if (isListRequest(url, init)) return Promise.resolve(emptyOverview());
      if (isSimilarRequest(url, init)) return Promise.resolve(noSimilarProblems());
      return url.endsWith('/api/problems')
        ? new Promise<Response>((resolve) => (respond = resolve))
        : Promise.resolve(new Response(null, { status: 204 }));
    }),
  );
  return (response: Response) => act(async () => respond(response));
}

async function openFormFromOverview(user: UserEvent) {
  await user.click(await screen.findByRole('link', { name: 'Logga problem' }));
  await screen.findByRole('heading', { level: 1, name: 'Logga problem' });
}

function optionBox(radio: HTMLElement) {
  return radio.closest('label')?.querySelector('span');
}

function sentBody(fetchMock: ReturnType<typeof vi.fn>): unknown {
  const [, init] = postCalls(fetchMock)[0] as [string, RequestInit];
  return JSON.parse(init.body as string);
}

describe('Logga problem (V-3)', () => {
  it('flyttar fokus till rubriken när V-3 öppnas från översikten', async () => {
    signInAs('Personal');
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('link', { name: 'Logga problem' }));

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga problem' })).toHaveFocus();
  });

  it('AK-1.1.5: har kundens sex kategorier som knappar utan förval och ingen för säkerhetsärenden', async () => {
    signInAs('Personal');
    await openForm();

    const categories = within(screen.getByRole('radiogroup', { name: 'Kategori' })).getAllByRole(
      'radio',
    );

    expect(categories.map((radio) => radio.closest('label')?.textContent)).toEqual([
      'Hytt',
      'Restaurang/butik',
      'Städ',
      'Skyltning/hitta',
      'Teknik/wifi',
      'Övrigt',
    ]);
    categories.forEach((radio) => expect(radio).not.toBeChecked());
    expect(screen.queryByRole('radio', { name: /säkerhet/i })).not.toBeInTheDocument();
  });

  it('AK-1.1.5: visar hänvisningen till den ordinarie säkerhetsrapporteringen vid kategorierna', async () => {
    signInAs('Skiftledare');
    await openForm();

    const notice =
      'Säkerhetsärende? Logga det inte här. Rapportera det i den ordinarie säkerhetsrapporteringen.';
    expect(screen.getByText('Säkerhetsärende? Logga det inte här.')).toBeVisible();
    expect(screen.getByRole('radiogroup', { name: 'Kategori' })).toHaveAccessibleDescription(
      notice,
    );
  });

  it('har Låg, Medel och Hög utan förval', async () => {
    signInAs('Personal');
    await openForm();

    const severities = within(
      screen.getByRole('radiogroup', { name: 'Svårighetsgrad' }),
    ).getAllByRole('radio');

    expect(severities.map((radio) => radio.closest('label')?.textContent)).toEqual([
      'Låg',
      'Medel',
      'Hög',
    ]);
    severities.forEach((radio) => expect(radio).not.toBeChecked());
  });

  it('AK-1.1.4: markerar de fyra fälten och skickar inget när formuläret är tomt', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await save(user);

    expect(screen.getByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    const category = screen.getByRole('radiogroup', { name: 'Kategori' });
    expect(category).toHaveAttribute('aria-invalid', 'true');
    expect(category).toHaveAccessibleDescription(/Välj kategori\.$/);
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAccessibleDescription(
      /Fyll i plats\.$/,
    );
    const severity = screen.getByRole('radiogroup', { name: 'Svårighetsgrad' });
    expect(severity).toHaveAttribute('aria-invalid', 'true');
    expect(severity).toHaveAccessibleDescription('Välj svårighetsgrad.');
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveAttribute(
      'aria-invalid',
      'true',
    );
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveAccessibleDescription(
      /Skriv en kort beskrivning\.$/,
    );
    expect(screen.getByRole('radio', { name: 'Hytt' })).toHaveFocus();
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('AK-1.1.4: märker de fyra fälten som obligatoriska och beskriver dem med tipsen', async () => {
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();
    const location = screen.getByRole('textbox', { name: 'Plats' });
    const description = screen.getByRole('textbox', { name: 'Beskrivning' });
    const severity = screen.getByRole('radiogroup', { name: 'Svårighetsgrad' });
    const hint = 'T.ex. däck 7, hytt 7312 eller bildäck';
    const privacy = 'Skriv inte passagerarens namn eller andra personuppgifter i beskrivningen.';

    expect(screen.getByRole('radiogroup', { name: 'Kategori' })).toBeRequired();
    expect(location).toBeRequired();
    expect(severity).toBeRequired();
    expect(description).toBeRequired();
    expect(location).toHaveAccessibleDescription(hint);
    expect(description).toHaveAccessibleDescription(privacy);

    await save(user);

    expect(location).toHaveAccessibleDescription(`${hint} Fyll i plats.`);
    expect(severity).toHaveAccessibleDescription('Välj svårighetsgrad.');
    expect(description).toHaveAccessibleDescription(`${privacy} Skriv en kort beskrivning.`);
  });

  it('AK-1.1.4: har samma längder som API:t, 100 tecken för plats och 500 för beskrivning', async () => {
    signInAs('Personal');
    await openForm();

    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAttribute('maxlength', '100');
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveAttribute(
      'maxlength',
      '500',
    );
  });

  it('AK-1.1.4: flyttar fokus till Svårighetsgrad när det är det första fältet som saknas', async () => {
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user, { category: 'Hytt', location: 'Hytt 412' });
    await save(user);

    expect(screen.getByRole('radio', { name: 'Låg' })).toHaveFocus();
  });

  it('AK-1.1.4: visar det första fältet som saknas mitt i bilden, så att felrutan ovanför syns', async () => {
    const scroll = vi.spyOn(Element.prototype, 'scrollIntoView');
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await save(user);

    expect(scroll).toHaveBeenCalledWith({ block: 'center' });
    expect(scroll.mock.contexts.at(-1)).toBe(screen.getByRole('radio', { name: 'Hytt' }));
  });

  it('AK-1.1.4: ger knapparna i Kategori och Svårighetsgrad en felkant när valet saknas', async () => {
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();
    const radios = screen.getAllByRole('radio');
    radios.forEach((radio) => expect(optionBox(radio)).not.toHaveClass('border-high'));

    await save(user);

    radios.forEach((radio) => expect(optionBox(radio)).toHaveClass('border-high'));
  });

  it('AK-1.1.4: räknar en plats med bara blanksteg som tom', async () => {
    const fetchMock = vi.fn();
    vi.stubGlobal('fetch', fetchMock);
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user, { ...cabin, location: '   ' });
    await save(user);

    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveFocus();
    expect(screen.getByRole('radiogroup', { name: 'Kategori' })).not.toHaveAttribute(
      'aria-invalid',
    );
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).not.toHaveAttribute(
      'aria-invalid',
    );
    expect(fetchMock).not.toHaveBeenCalled();
  });

  it('AK-1.1.4: markerar fälten som API:t nekar med 400, med appens egna texter', async () => {
    respondWith(
      problemDetails(400, {
        errors: {
          Location: ['The Location field is required.'],
          '$.severity': ['The JSON value could not be converted.'],
        },
      }),
    );
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAccessibleDescription(
      /Fyll i plats\.$/,
    );
    expect(screen.getByRole('radiogroup', { name: 'Svårighetsgrad' })).toHaveAttribute(
      'aria-invalid',
      'true',
    );
    expect(screen.getByRole('radiogroup', { name: 'Kategori' })).not.toHaveAttribute(
      'aria-invalid',
    );
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).not.toHaveAttribute(
      'aria-invalid',
    );
    expect(screen.queryByText(/The Location field/)).not.toBeInTheDocument();
  });

  it('AK-1.1.4: tar bort API:ts markeringar när klientens kontroll stoppar nästa försök', async () => {
    const fetchMock = respondWith(
      problemDetails(400, { errors: { Location: ['The Location field is required.'] } }),
    );
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();
    await fillIn(user);
    await save(user);
    await screen.findByRole('alert');
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveAttribute('aria-invalid', 'true');

    await user.clear(screen.getByRole('textbox', { name: 'Beskrivning' }));
    await save(user);

    expect(screen.getByRole('textbox', { name: 'Plats' })).not.toHaveAttribute('aria-invalid');
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveAttribute(
      'aria-invalid',
      'true',
    );
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveFocus();
    expect(postCalls(fetchMock)).toHaveLength(1);
  });

  it('AK-1.1.6: säger att problemet inte sparades när API:t svarar 403, och behåller det ifyllda', async () => {
    respondWith(problemDetails(403));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Du har inte behörighet att logga problem. Problemet sparades inte.',
    );
    expect(screen.getByRole('radio', { name: 'Hytt' })).toBeChecked();
    expect(screen.getByRole('textbox', { name: 'Plats' })).toHaveValue('Hytt 412');
  });

  it('AK-1.1.1: skickar bara de fyra fälten, utan blanksteg runt texten, till POST /api/problems', async () => {
    const fetchMock = respondWith(jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user, { ...cabin, location: '  Hytt 412 ', description: ' Trasig läslampa  ' });
    await save(user);

    await screen.findByRole('heading', { level: 1, name: overviewHeading });
    const [url, init] = postCalls(fetchMock)[0] as [string, RequestInit];
    expect(url).toBe('http://localhost:5080/api/problems');
    expect(init.method).toBe('POST');
    expect(sentBody(fetchMock)).toEqual({
      category: 'Cabin',
      location: 'Hytt 412',
      severity: 'Medium',
      description: 'Trasig läslampa',
    });
    expect(postCalls(fetchMock)).toHaveLength(1);
  });

  it('AK-1.1.1: går tillbaka till översikten med en kvittens, med avgången och tiderna i svensk tid', async () => {
    respondWith(jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    expect(screen.getByText('Loggas på fartygets pågående avgång.')).toBeInTheDocument();
    await fillIn(user);
    await save(user);

    expect(
      await screen.findByRole('heading', { level: 1, name: overviewHeading }),
    ).toBeInTheDocument();
    const receipt = screen.getByRole('status');
    expect(receipt).toHaveTextContent('Problemet är sparat.');
    expect(receipt).toHaveTextContent('Medel Hytt, Hytt 412.');
    // Severity: colour, shape and text, never only text (CONTRIBUTING.md).
    expect(within(receipt).getByText('Medel').querySelector('svg')).not.toBeNull();
    expect(receipt).toHaveTextContent(
      'Loggat 9 dec. 14:32 på M/S Nordvind, avgången 9 dec. 14:00 från Göteborg till Frederikshavn.',
    );
  });

  it('flyttar fokus till kvittensen, så att en skärmläsare läser den', async () => {
    respondWith(jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    expect(await findReceipt()).toHaveFocus();
  });

  it('leder inte tillbaka till det skickade formuläret vid Bakåt efter sparandet', async () => {
    respondToSaveWith(() => jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    const router = renderAt('/');
    await openFormFromOverview(user);
    await fillIn(user);
    await save(user);
    await findReceipt();

    await act(() => router.navigate(-1));

    expect(
      await screen.findByRole('heading', { level: 1, name: overviewHeading }),
    ).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/');
    expect(screen.queryByText('Problemet är sparat.')).not.toBeInTheDocument();
  });

  it('visar inte kvittensen igen vid Bakåt från V-3', async () => {
    respondToSaveWith(() => jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    const router = renderAt('/');
    await openFormFromOverview(user);
    await fillIn(user);
    await save(user);
    await findReceipt();
    await openFormFromOverview(user);

    await act(() => router.navigate(-1));

    await screen.findByRole('heading', { level: 1, name: overviewHeading });
    expect(screen.queryByText('Problemet är sparat.')).not.toBeInTheDocument();
  });

  it('visar inte förra användarens kvittens när nästa användare trycker Bakåt', async () => {
    respondToSaveWith(() => jsonResponse(201, savedOnShip));
    signInAs('Personal');
    const user = userEvent.setup();
    const router = renderAt('/');
    await openFormFromOverview(user);
    await fillIn(user);
    await save(user);
    await findReceipt();
    await openFormFromOverview(user);
    await user.click(screen.getByRole('button', { name: 'Logga ut' }));
    await screen.findByRole('heading', { level: 1, name: 'Logga in' });
    act(() => signInAs('Skiftledare'));
    await screen.findByRole('heading', { level: 1, name: overviewHeading });

    await act(() => router.navigate(-1));

    await screen.findByRole('heading', { level: 1, name: overviewHeading });
    expect(screen.queryByText('Problemet är sparat.')).not.toBeInTheDocument();
    expect(screen.queryByText(/Hytt 412/)).not.toBeInTheDocument();
  });

  it('låter ett sent svar vara när användaren har gått vidare till ett nytt formulär', async () => {
    const respond = answerSaveLater();
    signInAs('Personal');
    const user = userEvent.setup();
    const router = renderAt('/');
    await openFormFromOverview(user);
    await fillIn(user);
    await save(user);
    await user.click(screen.getByRole('link', { name: 'Översikt' }));
    await openFormFromOverview(user);

    await respond(jsonResponse(201, savedOnShip));

    expect(screen.getByRole('heading', { level: 1, name: 'Logga problem' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/problems/new');
    expect(screen.queryByText('Problemet är sparat.')).not.toBeInTheDocument();
  });

  it('visar inte ett sent svar för nästa användare efter Logga ut', async () => {
    const respond = answerSaveLater();
    signInAs('Personal');
    const user = userEvent.setup();
    const router = renderAt('/');
    await openFormFromOverview(user);
    await fillIn(user);
    await save(user);
    await user.click(screen.getByRole('button', { name: 'Logga ut' }));
    await screen.findByRole('heading', { level: 1, name: 'Logga in' });
    act(() => signInAs('Skiftledare'));
    await screen.findByRole('heading', { level: 1, name: overviewHeading });
    await openFormFromOverview(user);

    await respond(jsonResponse(201, savedOnShip));

    expect(screen.getByRole('heading', { level: 1, name: 'Logga problem' })).toBeInTheDocument();
    expect(router.state.location.pathname).toBe('/problems/new');
    expect(screen.queryByText('Problemet är sparat.')).not.toBeInTheDocument();
  });

  it('AK-1.1.2: kvittensen för en terminal har ingen avgång', async () => {
    respondWith(jsonResponse(201, savedOnTerminal));
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    expect(screen.getByText('Loggas på terminalen.')).toBeInTheDocument();
    await fillIn(user);
    await save(user);

    const receipt = await findReceipt();
    expect(receipt).toHaveTextContent('Loggat 9 dec. 14:32 på Terminal Göteborg.');
    expect(receipt).not.toHaveTextContent('avgången');
  });

  it('AK-1.1.3: loggar ett passagerarklagomål med Övrigt i samma formulär', async () => {
    const fetchMock = respondWith(jsonResponse(201, { ...savedOnShip, category: 'Other' }));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user, {
      category: 'Övrigt',
      location: 'Café däck 7',
      severity: 'Låg',
      description: 'Passagerare påpekar att mjölken är slut',
    });
    await save(user);

    await findReceipt();
    expect(sentBody(fetchMock)).toEqual({
      category: 'Other',
      location: 'Café däck 7',
      severity: 'Low',
      description: 'Passagerare påpekar att mjölken är slut',
    });
  });

  it('skapar bara ett problem när Spara problem trycks två gånger', async () => {
    const fetchMock = vi.fn(neverResponds);
    vi.stubGlobal('fetch', fetchMock);
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await user.dblClick(screen.getByRole('button', { name: 'Spara problem' }));
    await user.type(screen.getByRole('textbox', { name: 'Plats' }), '{Enter}');

    expect(screen.getByRole('button', { name: 'Sparar …' })).toHaveAttribute(
      'aria-disabled',
      'true',
    );
    expect(postCalls(fetchMock)).toHaveLength(1);
  });

  it('säger att fartyget saknar pågående avgång vid 409, och behåller det ifyllda', async () => {
    respondWith(problemDetails(409, { title: 'Fartyget har ingen pågående avgång.' }));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      'Fartyget har ingen pågående avgång. Problemet sparades inte. Försök igen när avgången har börjat.',
    );
    // In a phone the error box is far above the button, so it takes the focus and is scrolled to.
    expect(alert).toHaveFocus();
    expect(screen.getByRole('textbox', { name: 'Beskrivning' })).toHaveValue('Trasig läslampa');
  });

  it('tömmer sessionen och visar inloggningen när API:t svarar 401', async () => {
    respondWith(problemDetails(401));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('Du har loggats ut. Logga in igen.');
    expect(screen.getByRole('status')).toHaveFocus();
    expect(getSession()).toBeNull();
  });

  it('säger att problemet kan ha sparats när servern inte svarar i tid', async () => {
    vi.spyOn(AbortSignal, 'timeout').mockImplementation(() =>
      AbortSignal.abort(new DOMException('', 'TimeoutError')),
    );
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      'Servern svarade inte i tid. Problemet kan ha sparats. Titta i översikten innan du försöker igen.',
    );
    expect(alert).toHaveFocus();
  });

  it.each([
    [
      'servern inte går att nå',
      () => vi.fn().mockRejectedValue(new TypeError('Failed to fetch')),
      'Det gick inte att nå servern. Kontrollera anslutningen och försök igen.',
    ],
    [
      'servern svarar 500',
      () => vi.fn(() => Promise.resolve(problemDetails(500))),
      'Det gick inte att spara problemet. Försök igen om en stund.',
    ],
  ])('visar ett begripligt fel när %s', async (_case, createFetch, message) => {
    vi.stubGlobal('fetch', createFetch());
    signInAs('Personal');
    const user = userEvent.setup();
    await openForm();

    await fillIn(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent(message);
  });
});
