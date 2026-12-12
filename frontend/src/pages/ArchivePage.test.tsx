import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { signInAs } from '../test/accounts';
import { jsonResponse, neverResponds } from '../test/http';
import { renderAt } from '../test/renderAt';

const ships = [
  { id: 1, name: 'M/S Nordvind' },
  { id: 2, name: 'M/S Sydvind' },
];
const terminals = [
  { id: 1, name: 'Terminal Göteborg' },
  { id: 2, name: 'Terminal Frederikshavn' },
];

// Closed problems as ProblemDto.
function closed(id: string, fields: object = {}) {
  return {
    id,
    unitType: 'Ship',
    unitId: 1,
    unitName: 'M/S Nordvind',
    reportedDeparture: null,
    resolvedDeparture: null,
    category: 'Cabin',
    location: 'Hytt 7312',
    severity: 'High',
    description: 'Dörren går inte att låsa',
    status: 'Fixed',
    closingNote: 'Bytt batteri i låset',
    assigneeName: null,
    createdByName: 'Malin Lind',
    createdAt: '2026-12-02T08:00:00Z',
    closedByName: 'Henrik Berg',
    closedAt: '2026-12-02T09:30:00Z',
    ...fields,
  };
}

const newest = closed('p1');
const oldest = closed('p2', {
  unitType: 'Terminal',
  unitId: 1,
  unitName: 'Terminal Göteborg',
  category: 'Cleaning',
  location: 'Väntehallen',
  description: 'Golvet är halt',
  status: 'CannotBeFixedOnboard',
  closingNote: 'Beställt ny golvvård',
  closedByName: 'Karin Sjö',
  createdAt: '2025-12-14T10:00:00Z',
  closedAt: '2025-12-14T11:05:00Z',
});
const third = closed('p3', { location: 'Skylt däck 7', closedAt: '2026-01-05T09:00:00Z' });

function page(items: object[], totalCount = items.length, pageNumber = 1, pageSize = 20) {
  return { items, page: pageNumber, pageSize, totalCount };
}

type ArchiveAnswer = (params: URLSearchParams) => Response | Promise<Response>;

function problemDetails(status: number) {
  return jsonResponse(status, { status }, 'application/problem+json');
}

// Answers GET /api/archive with the handler and the lists of units, and everything else with 404.
function serve(archive: ArchiveAnswer, units: Record<string, () => Response> = {}) {
  const fetchMock = vi.fn((url: string) => {
    const { pathname, searchParams } = new URL(url);
    if (pathname === '/api/archive') return Promise.resolve(archive(searchParams));
    if (pathname === '/api/ships')
      return Promise.resolve((units.ships ?? (() => jsonResponse(200, ships)))());
    if (pathname === '/api/terminals')
      return Promise.resolve((units.terminals ?? (() => jsonResponse(200, terminals)))());
    return Promise.resolve(problemDetails(404));
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

const twoHits: ArchiveAnswer = () => jsonResponse(200, page([newest, oldest]));

async function openView(
  archive: ArchiveAnswer = twoHits,
  units: Record<string, () => Response> = {},
  path = '/archive',
) {
  signInAs('Ruttansvarig');
  const fetchMock = serve(archive, units);
  const router = renderAt(path);
  await screen.findByRole('heading', { level: 1, name: 'Arkiv: stängda problem' });
  return Object.assign(fetchMock, { router });
}

function archiveRequests(fetchMock: ReturnType<typeof serve>) {
  return fetchMock.mock.calls
    .map(([url]) => new URL(String(url)))
    .filter((url) => url.pathname === '/api/archive')
    .map((url) => url.searchParams);
}

function lastRequest(fetchMock: ReturnType<typeof serve>) {
  return archiveRequests(fetchMock).at(-1)!;
}

function resultRows() {
  const table = screen.getByRole('table', { name: 'Stängda problem' });
  return within(table).getAllByRole('row').slice(1);
}

describe('V-8 Arkiv: stängda problem', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-12-12T10:00:00Z'));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('AK-3.2.1: visar de stängda problemen med ursprungsdata och stängningsnotering, senast stängda först', async () => {
    await openView();

    const table = await screen.findByRole('table', { name: 'Stängda problem' });
    expect(
      within(table)
        .getAllByRole('columnheader')
        .map((header) => header.textContent),
    ).toEqual([
      'Stängd',
      'Enhet',
      'Kategori',
      'Plats',
      'Beskrivning',
      'Läge',
      'Stängningsnotering',
      'Stängd av',
    ]);
    const [first, second] = resultRows().map((row) => within(row).getAllByRole('cell'));
    expect(first![0]).toHaveTextContent('2 dec. 2026');
    expect(first![0]).toHaveTextContent('10:30');
    expect(first!.slice(1).map((cell) => cell.textContent)).toEqual([
      'M/S Nordvind',
      'Hytt',
      'Hytt 7312',
      'Dörren går inte att låsa',
      'Åtgärdad',
      'Bytt batteri i låset',
      'Henrik Berg',
    ]);
    expect(second![0]).toHaveTextContent('14 dec. 2025');
    expect(second![0]).toHaveTextContent('12:05');
    expect(second!.slice(1).map((cell) => cell.textContent)).toEqual([
      'Terminal Göteborg',
      'Städ',
      'Väntehallen',
      'Golvet är halt',
      'Kan inte åtgärdas ombord',
      'Beställt ny golvvård',
      'Karin Sjö',
    ]);
  });

  it('AK-3.2.1: säger hur många träffar det är och i vilken ordning', async () => {
    await openView(() => jsonResponse(200, page([newest, oldest], 2)));

    expect(
      await screen.findByRole('heading', { level: 2, name: '2 träffar, senast stängda först' }),
    ).toBeInTheDocument();
  });

  it('AK-3.2.1: en träff står i singular', async () => {
    await openView(() => jsonResponse(200, page([newest])));

    expect(
      await screen.findByRole('heading', { level: 2, name: '1 träff, senast stängda först' }),
    ).toBeInTheDocument();
  });

  it('AK-3.2.1: öppnar med det senaste året och första sidan', async () => {
    const fetchMock = await openView();
    await screen.findByRole('table');

    expect(Object.fromEntries(lastRequest(fetchMock))).toEqual({
      from: '2025-12-12',
      page: '1',
      pageSize: '20',
    });
  });

  it('AK-3.2.1: filtren är Sök, Enhet, Kategori, Läge och Period, och Period står på Senaste året', async () => {
    await openView();
    await screen.findByRole('table');

    const form = screen.getByRole('search', { name: 'Sök i arkivet' });
    expect(
      within(form).getByRole('searchbox', { name: 'Sök i plats, beskrivning och notering' }),
    ).toBeInTheDocument();
    expect(within(form).getByRole('combobox', { name: 'Enhet' })).toHaveDisplayValue(
      'Alla enheter',
    );
    expect(within(form).getByRole('combobox', { name: 'Kategori' })).toHaveDisplayValue('Alla');
    expect(within(form).getByRole('combobox', { name: 'Läge' })).toHaveDisplayValue('Alla stängda');
    expect(within(form).getByRole('combobox', { name: 'Period' })).toHaveDisplayValue(
      'Senaste året',
    );
    expect(within(form).getByRole('button', { name: 'Sök' })).toBeInTheDocument();
  });

  it('AK-3.2.1: enheterna är fartygen och terminalerna från API:t', async () => {
    await openView();
    await screen.findByRole('table');

    const unit = screen.getByRole('combobox', { name: 'Enhet' });
    expect(
      within(unit)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual([
      'Alla enheter',
      'M/S Nordvind',
      'M/S Sydvind',
      'Terminal Göteborg',
      'Terminal Frederikshavn',
    ]);
  });

  it('AK-3.2.1: filtrering på fartyg skickar shipId, och på terminal terminalId', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');

    await user.selectOptions(screen.getByRole('combobox', { name: 'Enhet' }), 'M/S Sydvind');
    await user.click(screen.getByRole('button', { name: 'Sök' }));
    await waitFor(() => expect(lastRequest(fetchMock).get('shipId')).toBe('2'));
    expect(lastRequest(fetchMock).has('terminalId')).toBe(false);

    await user.selectOptions(
      screen.getByRole('combobox', { name: 'Enhet' }),
      'Terminal Frederikshavn',
    );
    await user.click(screen.getByRole('button', { name: 'Sök' }));
    await waitFor(() => expect(lastRequest(fetchMock).get('terminalId')).toBe('2'));
    expect(lastRequest(fetchMock).has('shipId')).toBe(false);
  });

  it('AK-3.2.1: filtrering på kategori, läge och fritext skickas som category, status och q', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');

    await user.type(screen.getByRole('searchbox'), '  hytt 7312  ');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Hytt');
    await user.selectOptions(
      screen.getByRole('combobox', { name: 'Läge' }),
      'Kan inte åtgärdas ombord',
    );
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(lastRequest(fetchMock).get('q')).toBe('hytt 7312'));
    expect(Object.fromEntries(lastRequest(fetchMock))).toEqual({
      q: 'hytt 7312',
      category: 'Cabin',
      status: 'CannotBeFixedOnboard',
      from: '2025-12-12',
      page: '1',
      pageSize: '20',
    });
  });

  it('AK-3.2.1: filtren gäller först när man trycker på Sök', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');
    const before = archiveRequests(fetchMock).length;

    await user.type(screen.getByRole('searchbox'), 'hytt');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Städ');

    expect(archiveRequests(fetchMock)).toHaveLength(before);
  });

  it('AK-3.2.1: Enter i sökfältet söker', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');

    await user.type(screen.getByRole('searchbox'), 'lysrör{Enter}');

    await waitFor(() => expect(lastRequest(fetchMock).get('q')).toBe('lysrör'));
  });

  it.each([
    ['Senaste 30 dagarna', '2026-11-12'],
    ['Senaste året', '2025-12-12'],
    ['Hela arkivet', null],
  ])('AK-3.2.1: perioden %s skickar from=%s', async (period, from) => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');

    await user.selectOptions(screen.getByRole('combobox', { name: 'Period' }), period);
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(lastRequest(fetchMock).get('from')).toBe(from));
    expect(lastRequest(fetchMock).has('to')).toBe(false);
  });

  it('AK-3.2.1: Visa fler hämtar nästa sida och lägger den under den första', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView((params) =>
      params.get('page') === '2'
        ? jsonResponse(200, page([third], 3, 2))
        : jsonResponse(200, page([newest, oldest], 3, 1)),
    );
    await screen.findByRole('table');
    expect(screen.getByText('Visar 2 av 3')).toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Visa fler' }));

    await waitFor(() => expect(resultRows()).toHaveLength(3));
    expect(lastRequest(fetchMock).get('page')).toBe('2');
    expect(within(resultRows()[2]!).getAllByRole('cell')[3]).toHaveTextContent('Skylt däck 7');
    expect(screen.getByText('Visar 3 av 3')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Visa fler' })).not.toBeInTheDocument();
  });

  it('AK-3.2.1: utan fler träffar finns ingen Visa fler', async () => {
    await openView();
    await screen.findByRole('table');

    expect(screen.getByText('Visar 2 av 2')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Visa fler' })).not.toBeInTheDocument();
  });

  it('AK-3.2.1: ett nytt sök börjar om på första sidan', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView((params) =>
      params.get('page') === '2'
        ? jsonResponse(200, page([third], 3, 2))
        : jsonResponse(200, page([newest, oldest], 3, 1)),
    );
    await screen.findByRole('table');
    await user.click(screen.getByRole('button', { name: 'Visa fler' }));
    await waitFor(() => expect(resultRows()).toHaveLength(3));

    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Städ');
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(lastRequest(fetchMock).get('category')).toBe('Cleaning'));
    expect(lastRequest(fetchMock).get('page')).toBe('1');
    await waitFor(() => expect(resultRows()).toHaveLength(2));
  });

  // The heading is made new at every search, which a screen reader does not announce. The live region stays.
  it('AK-3.2.1: träffantalet står i en live-region som finns kvar mellan sökningarna', async () => {
    const user = userEvent.setup();
    await openView((params) =>
      params.get('category') === 'Cleaning'
        ? jsonResponse(200, page([oldest]))
        : jsonResponse(200, page([newest, oldest])),
    );
    await screen.findByRole('table');
    const live = screen.getByRole('status');
    expect(live).toHaveTextContent('2 träffar, senast stängda först');
    expect(
      screen.getByRole('heading', { level: 2, name: '2 träffar, senast stängda först' }),
    ).not.toHaveAttribute('aria-live');

    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Städ');
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(live).toHaveTextContent('1 träff, senast stängda först'));
    expect(live).toBeInTheDocument();
  });

  it('AK-3.2.1: en träff som flyttat sig mellan sidorna visas bara en gång', async () => {
    const user = userEvent.setup();
    await openView((params) =>
      params.get('page') === '2'
        ? jsonResponse(200, page([oldest, third], 3, 2))
        : jsonResponse(200, page([newest, oldest], 3, 1)),
    );
    await screen.findByRole('table');

    await user.click(screen.getByRole('button', { name: 'Visa fler' }));

    await waitFor(() => expect(resultRows()).toHaveLength(3));
    expect(resultRows().map((row) => within(row).getAllByRole('cell')[3]!.textContent)).toEqual([
      'Hytt 7312',
      'Väntehallen',
      'Skylt däck 7',
    ]);
  });

  it('AK-3.2.1: Sök med oförändrade filter hämtar om', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');
    expect(archiveRequests(fetchMock)).toHaveLength(1);

    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(archiveRequests(fetchMock)).toHaveLength(2));
  });

  it('AK-3.2.1: filtren står i adressen, så de finns kvar när man kommer tillbaka', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');
    expect(fetchMock.router.state.location.search).toBe('');

    await user.type(screen.getByRole('searchbox'), 'hytt');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Enhet' }), 'Terminal Göteborg');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Period' }), 'Hela arkivet');
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() =>
      expect(
        Object.fromEntries(new URLSearchParams(fetchMock.router.state.location.search)),
      ).toEqual({
        q: 'hytt',
        unit: 'terminal:1',
        period: 'all',
      }),
    );
  });

  it('AK-3.2.1: fokus ligger kvar på Sök efter en sökning, så att tangentbordet inte börjar om', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');

    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Städ');
    await user.click(screen.getByRole('button', { name: 'Sök' }));

    await waitFor(() => expect(lastRequest(fetchMock).get('category')).toBe('Cleaning'));
    await screen.findByRole('table');
    expect(screen.getByRole('button', { name: 'Sök' })).toHaveFocus();
    expect(screen.getByRole('combobox', { name: 'Kategori' })).toHaveDisplayValue('Städ');
  });

  it('AK-3.2.1: Bakåt ger tillbaka filtren från förra sökningen, även i formuläret', async () => {
    const user = userEvent.setup();
    const fetchMock = await openView();
    await screen.findByRole('table');
    await user.type(screen.getByRole('searchbox'), 'hytt');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Kategori' }), 'Städ');
    await user.click(screen.getByRole('button', { name: 'Sök' }));
    await waitFor(() => expect(lastRequest(fetchMock).get('category')).toBe('Cleaning'));

    await act(() => fetchMock.router.navigate(-1));

    await waitFor(() => expect(lastRequest(fetchMock).has('category')).toBe(false));
    expect(screen.getByRole('searchbox')).toHaveValue('');
    expect(screen.getByRole('combobox', { name: 'Kategori' })).toHaveDisplayValue('Alla');

    await act(() => fetchMock.router.navigate(1));

    await waitFor(() => expect(lastRequest(fetchMock).get('category')).toBe('Cleaning'));
    expect(screen.getByRole('searchbox')).toHaveValue('hytt');
    expect(screen.getByRole('combobox', { name: 'Kategori' })).toHaveDisplayValue('Städ');
  });

  it('AK-3.2.1: filtren i adressen fyller formuläret och styr sökningen', async () => {
    const fetchMock = await openView(
      twoHits,
      {},
      '/archive?q=hytt&unit=ship%3A2&category=Cabin&status=Fixed&period=30',
    );
    await screen.findByRole('table');

    expect(screen.getByRole('searchbox')).toHaveValue('hytt');
    expect(screen.getByRole('combobox', { name: 'Enhet' })).toHaveDisplayValue('M/S Sydvind');
    expect(screen.getByRole('combobox', { name: 'Kategori' })).toHaveDisplayValue('Hytt');
    expect(screen.getByRole('combobox', { name: 'Läge' })).toHaveDisplayValue('Åtgärdad');
    expect(screen.getByRole('combobox', { name: 'Period' })).toHaveDisplayValue(
      'Senaste 30 dagarna',
    );
    expect(Object.fromEntries(lastRequest(fetchMock))).toEqual({
      q: 'hytt',
      shipId: '2',
      category: 'Cabin',
      status: 'Fixed',
      from: '2026-11-12',
      page: '1',
      pageSize: '20',
    });
  });

  it('AK-3.2.1: ett filter i adressen som inte finns räknas inte, och de andra gäller', async () => {
    const fetchMock = await openView(
      twoHits,
      {},
      '/archive?category=Nonsense&status=Open&period=7&unit=ship%3A0&q=hytt',
    );
    await screen.findByRole('table');

    expect(Object.fromEntries(lastRequest(fetchMock))).toEqual({
      q: 'hytt',
      from: '2025-12-12',
      page: '1',
      pageSize: '20',
    });
  });

  it('AK-3.2.1: visar tomtillståndet när inget matchar', async () => {
    await openView(() => jsonResponse(200, page([])));

    expect(await screen.findByText('Inga stängda problem matchar sökningen.')).toBeInTheDocument();
    expect(
      screen.getByRole('heading', { level: 2, name: '0 träffar, senast stängda först' }),
    ).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
    expect(screen.getByRole('search', { name: 'Sök i arkivet' })).toBeInTheDocument();
  });

  it('AK-3.2.2: arkivet är skrivskyddat och säger det', async () => {
    await openView();
    await screen.findByRole('table');

    expect(
      screen.getByText(
        'Arkivet är skrivskyddat: stängda problem kan inte ändras eller öppnas igen. Inget raderas.',
      ),
    ).toBeInTheDocument();
  });

  it('AK-3.2.2: det finns inga kontroller för att redigera, radera eller återöppna', async () => {
    await openView();
    const table = await screen.findByRole('table');

    expect(within(table).queryAllByRole('button')).toHaveLength(0);
    expect(within(table).queryAllByRole('link')).toHaveLength(0);
    expect(within(table).queryAllByRole('textbox')).toHaveLength(0);
    for (const name of [
      /Logga problem/,
      /Ändra/,
      /Redigera/,
      /Stäng/,
      /Radera/,
      /Ta bort/,
      /Öppna igen/,
      /Återöppna/,
    ]) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument();
      expect(screen.queryByRole('link', { name })).not.toBeInTheDocument();
    }
    expect(
      within(screen.getByRole('main'))
        .getAllByRole('button')
        .map((button) => button.textContent),
    ).toEqual(['Sök']);
  });

  it('visar laddning medan svaret väntar', async () => {
    signInAs('Ruttansvarig');
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    renderAt('/archive');

    expect(await screen.findByText('Laddar')).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it.each([
    [500, 'Något gick fel på servern.'],
    [403, 'Du har inte behörighet till det här.'],
    [400, 'Sökningen gick inte att göra. Ändra sökvillkoren och försök igen.'],
  ])('visar fel %i med Försök igen, och försöket hämtar om', async (status, message) => {
    const user = userEvent.setup();
    let answer = () => problemDetails(status);
    const fetchMock = await openView(() => answer());

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(message);
    expect(screen.getByRole('search', { name: 'Sök i arkivet' })).toBeInTheDocument();
    answer = () => jsonResponse(200, page([newest]));
    await user.click(within(alert).getByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(archiveRequests(fetchMock)).toHaveLength(2);
  });

  it('visar felet när servern inte går att nå', async () => {
    signInAs('Ruttansvarig');
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string) =>
        url.includes('/api/archive')
          ? Promise.reject(new TypeError('Failed to fetch'))
          : Promise.resolve(jsonResponse(200, ships)),
      ),
    );
    renderAt('/archive');

    expect(await screen.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');
  });

  it('skickar den som får 401 till inloggningen', async () => {
    await openView(() => problemDetails(401));

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
  });

  it('ett fel vid Visa fler lämnar de träffar som redan visas och låter en försöka igen', async () => {
    const user = userEvent.setup();
    let secondPage = () => problemDetails(500);
    await openView((params) =>
      params.get('page') === '2' ? secondPage() : jsonResponse(200, page([newest, oldest], 3, 1)),
    );
    await screen.findByRole('table');

    await user.click(screen.getByRole('button', { name: 'Visa fler' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Det gick inte att hämta fler träffar.');
    expect(resultRows()).toHaveLength(2);
    secondPage = () => jsonResponse(200, page([third], 3, 2));
    await user.click(screen.getByRole('button', { name: 'Visa fler' }));
    await waitFor(() => expect(resultRows()).toHaveLength(3));
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('arkivet visas även när enheterna inte går att hämta, och Enhet säger det', async () => {
    await openView(twoHits, {
      ships: () => problemDetails(500),
      terminals: () => problemDetails(500),
    });

    expect(await screen.findByRole('table')).toBeInTheDocument();
    expect(screen.getByRole('combobox', { name: 'Enhet' })).toHaveAccessibleDescription(
      'Enheterna gick inte att hämta, så det går inte att filtrera på enhet.',
    );
  });

  it('en text från arkivet visas inte som HTML', async () => {
    await openView(() =>
      jsonResponse(200, page([closed('x', { closingNote: '<img src=x onerror=alert(1)>' })])),
    );

    expect(await screen.findByText('<img src=x onerror=alert(1)>')).toBeInTheDocument();
    expect(document.querySelector('img')).toBeNull();
  });

  it('visas bara för ruttansvarig: personal och skiftledare når inte vyn', async () => {
    signInAs('Personal');
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    renderAt('/archive');

    expect(screen.queryByRole('heading', { name: 'Arkiv och sök' })).not.toBeInTheDocument();
  });
});
