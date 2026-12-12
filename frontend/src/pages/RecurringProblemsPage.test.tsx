import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { signInAs } from '../test/accounts';
import { jsonResponse, neverResponds } from '../test/http';
import { renderAt } from '../test/renderAt';

const ships = [
  { id: 1, name: 'M/S Nordvind' },
  { id: 2, name: 'M/S Sydvind' },
];

// The answers from GET /api/recurring-problems, as RecurringProblemDto in the backend.
const nordvindTopFive = [
  recurring('Cabin', 'Hytt 7312', 9, 1, '2026-12-07T19:00:00Z', [
    'a1',
    'a2',
    'a3',
    'a4',
    'a5',
    'a6',
    'a7',
    'a8',
    'a9',
  ]),
  recurring('SignageAndWayfinding', 'Butik däck 7', 6, 1, '2026-12-08T10:00:00Z', ['b1', 'b2']),
  recurring('Cleaning', 'Toalett däck 8 akter', 4, 1, '2026-12-08T09:00:00Z', ['c1', 'c2']),
  recurring('TechnologyAndWifi', 'Trappa däck 6', 3, 0, '2026-12-04T09:00:00Z', ['d1', 'd2']),
  recurring('Cabin', 'Hytt 5104', 2, 1, '2026-12-08T08:00:00Z', ['e1', 'e2']),
];

const sydvindTopFive = [
  recurring('Cabin', 'Hytt 5120', 3, 1, '2026-12-08T08:00:00Z', ['f1', 'f2', 'f3']),
  recurring('RestaurantAndShop', 'Butik däck 7', 2, 0, '2026-12-02T08:00:00Z', ['g1', 'g2']),
];

function recurring(
  category: string,
  location: string,
  count: number,
  openCount: number,
  lastReportedAt: string,
  problemIds: string[],
) {
  return { category, location, count, openCount, lastReportedAt, problemIds };
}

// A problem as ProblemDto, with the fields that the occurrences show.
function problem(id: string, fields: object = {}) {
  return {
    id,
    unitType: 'Ship',
    unitId: 1,
    unitName: 'M/S Nordvind',
    reportedDeparture: {
      id: 12,
      code: 'AVG-261207-N2',
      from: 'Göteborg',
      to: 'Frederikshavn',
      departsAt: '2026-12-07T18:00:00Z',
    },
    resolvedDeparture: null,
    category: 'Cabin',
    location: 'Hytt 7312',
    severity: 'High',
    description: 'Dörren går inte att låsa',
    status: 'Open',
    closingNote: null,
    assigneeName: null,
    createdByName: 'Malin Lind',
    createdAt: '2026-12-07T19:30:00Z',
    closedByName: null,
    closedAt: null,
    ...fields,
  };
}

type Answer = Response | (() => Response);

// Answers each path with a new Response, so that the body can be read again, and a path that is not in the list
// with 404.
function serve(answers: Record<string, Answer>) {
  const fetchMock = vi.fn((url: string) => {
    const answer = answers[url.replace('http://localhost:5080', '')];
    if (!answer) return Promise.resolve(problemDetails(404));
    return Promise.resolve(typeof answer === 'function' ? answer() : answer.clone());
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

function problemDetails(status: number) {
  return jsonResponse(status, { status }, 'application/problem+json');
}

const ok = (body: unknown) => () => jsonResponse(200, body);

const everything = {
  '/api/ships': ok(ships),
  '/api/recurring-problems?shipId=1': ok(nordvindTopFive),
  '/api/recurring-problems?shipId=2': ok(sydvindTopFive),
};

async function openView(
  answers: Record<string, Answer> = everything,
  path = '/recurring-problems',
) {
  signInAs('Ruttansvarig');
  const fetchMock = serve(answers);
  const router = renderAt(path);
  await screen.findByRole('heading', { level: 1, name: 'Topp fem återkommande per fartyg' });
  return { fetchMock, router };
}

function tableRows() {
  const table = screen.getByRole('table', { name: /^Topp fem återkommande problem på/ });
  return within(table).getAllByRole('row').slice(1);
}

describe('V-7 Topp fem återkommande per fartyg', () => {
  it('AK-3.1.2: visar de fem vanligaste kombinationerna på det första fartyget med antal, senast loggad och öppna nu', async () => {
    await openView();

    const table = await screen.findByRole('table', {
      name: 'Topp fem återkommande problem på M/S Nordvind',
    });
    expect(
      within(table)
        .getAllByRole('columnheader')
        .map((header) => header.textContent),
    ).toEqual([
      '#',
      'Kategori',
      'Plats',
      'Antal senaste 30 dagarna',
      'Senast loggad',
      'Öppna nu',
      'Detaljer',
    ]);
    const rows = tableRows().map((row) =>
      within(row)
        .getAllByRole('cell')
        .slice(0, 6)
        .map((cell) => cell.textContent),
    );
    expect(rows).toEqual([
      ['1', 'Hytt', 'Hytt 7312', '9', '7 dec.', '1'],
      ['2', 'Skyltning/hitta', 'Butik däck 7', '6', '8 dec.', '1'],
      ['3', 'Städ', 'Toalett däck 8 akter', '4', '8 dec.', '1'],
      ['4', 'Teknik/wifi', 'Trappa däck 6', '3', '4 dec.', '0'],
      ['5', 'Hytt', 'Hytt 5104', '2', '8 dec.', '1'],
    ]);
  });

  it('AK-3.1.2: frågar API:t om det första fartyget och visar rubriken och förklaringen', async () => {
    const { fetchMock } = await openView();

    await screen.findByRole('table');
    expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5080/api/recurring-problems?shipId=1',
      expect.objectContaining({ method: 'GET' }),
    );
    expect(
      screen.getByText(/^Återkommande betyder samma kategori och samma plats/),
    ).toHaveTextContent('Både öppna och stängda problem räknas, även ”Kan inte åtgärdas ombord”.');
  });

  it('AK-3.1.1: säger vilka 30 dagar som räknas', async () => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-12-10T10:00:00Z'));
    await openView();

    expect(
      screen.getByText('Samma kategori och samma plats senaste 30 dagarna, 10 nov.–10 dec. 2026'),
    ).toBeInTheDocument();
  });

  it('AK-3.1.2: fartygsvalet har ett fartygs namn per länk och markerar det valda', async () => {
    await openView();
    await screen.findByRole('table');

    const choice = screen.getByRole('navigation', { name: 'Fartyg' });
    const links = within(choice).getAllByRole('link');
    expect(links.map((link) => link.textContent)).toEqual(['M/S Nordvind', 'M/S Sydvind']);
    expect(links[0]).toHaveAttribute('aria-current', 'true');
    expect(links[1]).not.toHaveAttribute('aria-current');
  });

  it('AK-3.1.2: M/S Sydvind visar bara de två kombinationer som finns', async () => {
    const user = userEvent.setup();
    const { fetchMock } = await openView();
    await screen.findByRole('table');

    await user.click(screen.getByRole('link', { name: 'M/S Sydvind' }));

    const table = await screen.findByRole('table', {
      name: 'Topp fem återkommande problem på M/S Sydvind',
    });
    expect(within(table).getAllByRole('row')).toHaveLength(3);
    expect(tableRows().map((row) => within(row).getAllByRole('cell')[2]?.textContent)).toEqual([
      'Hytt 5120',
      'Butik däck 7',
    ]);
    expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5080/api/recurring-problems?shipId=2',
      expect.anything(),
    );
    expect(screen.getByRole('link', { name: 'M/S Sydvind' })).toHaveAttribute(
      'aria-current',
      'true',
    );
  });

  it('AK-3.1.2: fartyget i adressen väljs vid inläsning', async () => {
    await openView(everything, '/recurring-problems?fartyg=2');

    expect(
      await screen.findByRole('table', { name: 'Topp fem återkommande problem på M/S Sydvind' }),
    ).toBeInTheDocument();
  });

  it('AK-3.1.2: ett fartyg som inte finns i listan i adressen ger det första fartyget', async () => {
    await openView(everything, '/recurring-problems?fartyg=99');

    expect(
      await screen.findByRole('table', { name: 'Topp fem återkommande problem på M/S Nordvind' }),
    ).toBeInTheDocument();
  });

  it('AK-3.1.3: visar tomtillståndet i stället för en tom tabell', async () => {
    await openView({ ...everything, '/api/recurring-problems?shipId=1': ok([]) });

    expect(
      await screen.findByText('Inga återkommande problem på M/S Nordvind de senaste 30 dagarna.'),
    ).toBeInTheDocument();
    expect(
      screen.getByText('Inget problem har loggats mer än en gång med samma kategori och plats.'),
    ).toBeInTheDocument();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('UC-4.H steg 3: Visa detaljer hämtar de tre senaste förekomsterna och visar avgång, svårighetsgrad, läge och text', async () => {
    const user = userEvent.setup();
    const { fetchMock } = await openView({
      ...everything,
      '/api/problems/a1': ok(problem('a1')),
      '/api/problems/a2': ok(
        problem('a2', {
          severity: 'Medium',
          status: 'Fixed',
          closingNote: 'Bytte batteri i kortläsaren',
          reportedDeparture: {
            id: 11,
            code: 'AVG-261205-N1',
            from: 'Göteborg',
            to: 'Frederikshavn',
            departsAt: '2026-12-05T07:00:00Z',
          },
        }),
      ),
      '/api/problems/a3': ok(
        problem('a3', {
          severity: 'Low',
          status: 'CannotBeFixedOnboard',
          closingNote: 'Låset måste bytas av tekniker i land',
        }),
      ),
    });
    await screen.findByRole('table');
    const firstRow = tableRows()[0]!;

    await user.click(within(firstRow).getByRole('button', { name: 'Visa detaljer' }));

    const occurrences = await screen.findByRole('table', { name: 'Förekomster av Hytt 7312' });
    const rows = within(occurrences)
      .getAllByRole('row')
      .slice(1)
      .map((row) =>
        within(row)
          .getAllByRole('cell')
          .map((cell) => cell.textContent),
      );
    expect(rows).toEqual([
      ['7 dec. 19:00 Göteborg till Frederikshavn', 'Hög', 'Öppen', 'Dörren går inte att låsa'],
      [
        '5 dec. 08:00 Göteborg till Frederikshavn',
        'Medel',
        'Åtgärdad',
        'Bytte batteri i kortläsaren',
      ],
      [
        '7 dec. 19:00 Göteborg till Frederikshavn',
        'Låg',
        'Kan inte åtgärdas ombord',
        'Låset måste bytas av tekniker i land',
      ],
    ]);
    expect(fetchMock).not.toHaveBeenCalledWith(
      'http://localhost:5080/api/problems/a4',
      expect.anything(),
    );
    const toggle = within(firstRow).getByRole('button', { name: 'Dölj detaljer' });
    expect(toggle).toHaveAttribute('aria-expanded', 'true');
  });

  it('UC-4.H steg 3: Visa alla förekomster hämtar resten, och Dölj detaljer fäller ihop raden', async () => {
    const user = userEvent.setup();
    const answers: Record<string, Answer> = { ...everything };
    for (const id of ['a1', 'a2', 'a3', 'a4', 'a5', 'a6', 'a7', 'a8', 'a9']) {
      answers[`/api/problems/${id}`] = ok(problem(id, { description: `Förekomst ${id}` }));
    }
    await openView(answers);
    await screen.findByRole('table');
    const firstRow = tableRows()[0]!;
    await user.click(within(firstRow).getByRole('button', { name: 'Visa detaljer' }));
    await screen.findByRole('table', { name: 'Förekomster av Hytt 7312' });

    await user.click(screen.getByRole('button', { name: 'Visa alla 9 förekomster' }));

    await waitFor(() =>
      expect(
        within(screen.getByRole('table', { name: 'Förekomster av Hytt 7312' })).getAllByRole('row'),
      ).toHaveLength(10),
    );
    expect(screen.queryByRole('button', { name: /^Visa alla/ })).not.toBeInTheDocument();

    await user.click(within(firstRow).getByRole('button', { name: 'Dölj detaljer' }));

    expect(
      screen.queryByRole('table', { name: 'Förekomster av Hytt 7312' }),
    ).not.toBeInTheDocument();
    expect(within(firstRow).getByRole('button', { name: 'Visa detaljer' })).toHaveAttribute(
      'aria-expanded',
      'false',
    );
  });

  it('UC-4.H steg 3: en förekomst som inte går att hämta visar felet med Försök igen', async () => {
    const user = userEvent.setup();
    await openView({
      ...everything,
      '/api/problems/a1': () => problemDetails(500),
      '/api/problems/a2': ok(problem('a2')),
      '/api/problems/a3': ok(problem('a3')),
    });
    await screen.findByRole('table');

    await user.click(within(tableRows()[0]!).getByRole('button', { name: 'Visa detaljer' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Något gick fel på servern.');
    expect(within(alert).getByRole('button', { name: 'Försök igen' })).toBeInTheDocument();
  });

  it('AK-3.2.2: vyn är i läsläge och har inga kontroller för att logga, ändra, stänga eller radera', async () => {
    await openView();
    await screen.findByRole('table');

    expect(
      screen.getByText(
        'Läsläge: du ser hela rutten Göteborg–Frederikshavn men kan inte logga, ändra eller stänga problem.',
      ),
    ).toBeInTheDocument();
    for (const name of [/Logga problem/, /Ändra/, /Redigera/, /Stäng/, /Radera/, /Öppna igen/]) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument();
      expect(screen.queryByRole('link', { name })).not.toBeInTheDocument();
    }
  });

  it('visar laddning medan svaret väntar', async () => {
    signInAs('Ruttansvarig');
    vi.stubGlobal('fetch', vi.fn(neverResponds));
    renderAt('/recurring-problems');

    expect(await screen.findByRole('status')).toHaveTextContent('Laddar');
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it.each([
    [500, 'Något gick fel på servern.'],
    [403, 'Du har inte behörighet till det här.'],
    [404, 'Det du söker finns inte.'],
  ])(
    'visar fel %i för topp fem med Försök igen, och försöket hämtar om',
    async (status, message) => {
      const user = userEvent.setup();
      let answer = () => problemDetails(status);
      const { fetchMock } = await openView({
        ...everything,
        '/api/recurring-problems?shipId=1': () => answer(),
      });

      const alert = await screen.findByRole('alert');
      expect(alert).toHaveTextContent(message);
      answer = () => jsonResponse(200, nordvindTopFive);
      await user.click(within(alert).getByRole('button', { name: 'Försök igen' }));

      expect(await screen.findByRole('table')).toBeInTheDocument();
      expect(
        fetchMock.mock.calls.filter(([url]) =>
          String(url).endsWith('/recurring-problems?shipId=1'),
        ),
      ).toHaveLength(2);
    },
  );

  it('visar felet när servern inte går att nå, och fartygsvalet står kvar', async () => {
    signInAs('Ruttansvarig');
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string) =>
        url.endsWith('/api/ships')
          ? Promise.resolve(jsonResponse(200, ships))
          : Promise.reject(new TypeError('Failed to fetch')),
      ),
    );
    renderAt('/recurring-problems');

    expect(await screen.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');
    expect(screen.getByRole('navigation', { name: 'Fartyg' })).toBeInTheDocument();
  });

  it('visar felet när listan över fartyg inte går att hämta', async () => {
    await openView({ '/api/ships': () => problemDetails(500) });

    expect(await screen.findByRole('alert')).toHaveTextContent('Något gick fel på servern.');
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });

  it('skickar den som får 401 till inloggningen', async () => {
    await openView({
      ...everything,
      '/api/recurring-problems?shipId=1': () => problemDetails(401),
    });

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeInTheDocument();
  });

  it('en förekomst får inte visas som HTML', async () => {
    const user = userEvent.setup();
    await openView({
      ...everything,
      '/api/problems/a1': ok(problem('a1', { description: '<img src=x onerror=alert(1)>' })),
      '/api/problems/a2': ok(problem('a2')),
      '/api/problems/a3': ok(problem('a3')),
    });
    await screen.findByRole('table');

    await user.click(within(tableRows()[0]!).getByRole('button', { name: 'Visa detaljer' }));

    expect(await screen.findByText('<img src=x onerror=alert(1)>')).toBeInTheDocument();
    expect(document.querySelector('img')).toBeNull();
  });

  describe('på en smal skärm (under 1024 px)', () => {
    // jsdom has no layout, so the width is the answer of matchMedia.
    function narrowScreen() {
      vi.stubGlobal(
        'matchMedia',
        vi.fn(() => ({
          matches: false,
          addEventListener: () => undefined,
          removeEventListener: () => undefined,
        })),
      );
    }

    it('AK-3.1.2: varje kombination är ett kort med plats, kategori, antal, öppna nu och senast loggad, och ingen tabell', async () => {
      narrowScreen();
      await openView();

      const cards = within(
        await screen.findByRole('list', { name: 'Topp fem återkommande problem på M/S Nordvind' }),
      ).getAllByRole('listitem');
      expect(screen.queryByRole('table')).not.toBeInTheDocument();
      expect(cards).toHaveLength(5);
      expect(cards[0]).toHaveTextContent('1. Hytt 7312');
      expect(cards[0]).toHaveTextContent('Hytt');
      expect(
        within(cards[0]!)
          .getAllByRole('term')
          .map((term) => term.textContent),
      ).toEqual(['Antal senaste 30 dagarna', 'Öppna nu', 'Senast loggad']);
      expect(
        within(cards[0]!)
          .getAllByRole('definition')
          .map((value) => value.textContent),
      ).toEqual(['9', '1', '7 dec.']);
    });

    it('UC-4.H steg 3: Visa detaljer staplar förekomsternas fält med etikett, så att inget scrollas i sidled', async () => {
      narrowScreen();
      const user = userEvent.setup();
      await openView({
        ...everything,
        '/api/problems/a1': ok(problem('a1')),
        '/api/problems/a2': ok(
          problem('a2', { status: 'Fixed', closingNote: 'Bytte batteri i kortläsaren' }),
        ),
        '/api/problems/a3': ok(problem('a3')),
      });
      const cards = await screen.findByRole('list', {
        name: 'Topp fem återkommande problem på M/S Nordvind',
      });
      const firstCard = within(cards).getAllByRole('listitem')[0]!;

      await user.click(within(firstCard).getByRole('button', { name: 'Visa detaljer' }));

      const occurrences = await within(firstCard).findByRole('list', {
        name: 'Förekomster av Hytt 7312',
      });
      const second = within(occurrences).getAllByRole('listitem')[1]!;
      expect(
        within(second)
          .getAllByRole('term')
          .map((term) => term.textContent),
      ).toEqual(['Avgång', 'Svårighetsgrad', 'Läge', 'Beskrivning eller stängningsnotering']);
      expect(second).toHaveTextContent('Åtgärdad');
      expect(second).toHaveTextContent('Bytte batteri i kortläsaren');
      expect(within(firstCard).getByRole('button', { name: 'Dölj detaljer' })).toHaveAttribute(
        'aria-expanded',
        'true',
      );
    });
  });
});
