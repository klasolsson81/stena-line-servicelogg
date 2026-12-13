import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { callsTo, stubApi } from '../test/fakeApi';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';

// PublicDepartureDto and PublicDepartureDetailDto in the API. 13:00 UTC is 14:00 in Stockholm.
const nordvind = {
  id: 101,
  shipName: 'M/S Nordvind',
  from: 'Terminal Göteborg',
  to: 'Terminal Frederikshavn',
  departsAt: '2026-12-12T13:00:00Z',
  arrivesAt: '2026-12-12T16:15:00Z',
};
const sydvind = {
  id: 202,
  shipName: 'M/S Sydvind',
  from: 'Terminal Frederikshavn',
  to: 'Terminal Göteborg',
  departsAt: '2026-12-12T07:00:00Z',
  arrivesAt: '2026-12-12T10:15:00Z',
};
const restaurant = {
  text: 'Restaurangen på däck 7 stänger 30 minuter tidigare i dag.',
  publishedAt: '2026-12-12T13:20:00Z',
};
const payment = {
  text: 'Kortbetalning i butiken på däck 7 kan krångla under resan.',
  publishedAt: '2026-12-12T07:30:00Z',
};

const list = 'GET /api/public/departures';

function problemDetails(status: number) {
  return jsonResponse(status, { status }, 'application/problem+json');
}

function departures() {
  return screen.getByRole('list', { name: /Välj avgång i dag/ });
}

describe('Publik avgångssida (V-10)', () => {
  it('AK-3.4.1: en besökare utan inloggning väljer en avgång och växlar sedan till en annan samma dag', async () => {
    const fetchMock = stubApi({
      [list]: jsonResponse(200, [sydvind, nordvind]),
      'GET /api/public/departures/101': jsonResponse(200, { ...nordvind, messages: [restaurant] }),
      'GET /api/public/departures/202': jsonResponse(200, { ...sydvind, messages: [payment] }),
    });
    const user = userEvent.setup();
    renderAt('/departures');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Avgångsinformation' }),
    ).toBeVisible();
    expect(screen.getByText('Välj din avgång för att se meddelandena.')).toBeVisible();

    await user.click(
      within(await screen.findByRole('list', { name: /Välj avgång i dag/ })).getByRole('link', {
        name: /14:00/,
      }),
    );
    expect(await screen.findByText(restaurant.text)).toBeVisible();
    expect(within(departures()).getByRole('link', { name: /14:00/ })).toHaveAttribute(
      'aria-current',
      'true',
    );

    await user.click(within(departures()).getByRole('link', { name: /08:00/ }));
    expect(await screen.findByText(payment.text)).toBeVisible();
    expect(screen.queryByText(restaurant.text)).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Meddelanden för din avgång' })).toHaveFocus();

    // No token and no booking number: the calls carry no Authorization header.
    const headers = (fetchMock.mock.calls as [string, RequestInit | undefined][]).map(
      ([, init]) => new Headers(init?.headers),
    );
    expect(headers.every((h) => !h.has('Authorization'))).toBe(true);
  });

  // The departure that the visitor goes back to is already fetched, so its messages are shown at once.
  it('AK-3.4.1: flyttar fokus till meddelandena också när besökaren går tillbaka till en avgång', async () => {
    stubApi({
      [list]: jsonResponse(200, [sydvind, nordvind]),
      'GET /api/public/departures/101': jsonResponse(200, { ...nordvind, messages: [restaurant] }),
      'GET /api/public/departures/202': jsonResponse(200, { ...sydvind, messages: [payment] }),
    });
    const user = userEvent.setup();
    renderAt('/departures/101');
    expect(await screen.findByText(restaurant.text)).toBeVisible();

    await user.click(within(departures()).getByRole('link', { name: /08:00/ }));
    expect(await screen.findByText(payment.text)).toBeVisible();
    await user.click(within(departures()).getByRole('link', { name: /14:00/ }));

    expect(await screen.findByText(restaurant.text)).toBeVisible();
    expect(screen.getByRole('heading', { name: 'Meddelanden för din avgång' })).toHaveFocus();
  });

  it('AK-3.4.1: visar avgångens fartyg, tid och terminaler och när meddelandet publicerades', async () => {
    stubApi({
      [list]: jsonResponse(200, [nordvind]),
      'GET /api/public/departures/101': jsonResponse(200, { ...nordvind, messages: [restaurant] }),
    });
    renderAt('/departures/101');

    const section = await screen.findByRole('region', { name: 'Meddelanden för din avgång' });
    expect(await within(section).findByText(restaurant.text)).toBeVisible();
    expect(within(section).getByText(/14:00 Terminal Göteborg/)).toBeVisible();
    expect(within(section).getByText(/M\/S Nordvind/)).toBeVisible();
    expect(within(section).getByText('Publicerat 14:20')).toBeVisible();
  });

  it('AK-3.4.2: visar att inga serviceavvikelser har publicerats när avgången saknar meddelanden', async () => {
    stubApi({
      [list]: jsonResponse(200, [nordvind]),
      'GET /api/public/departures/101': jsonResponse(200, { ...nordvind, messages: [] }),
    });
    renderAt('/departures/101');

    expect(
      await screen.findByText('Inga serviceavvikelser har publicerats för avgången.'),
    ).toBeVisible();
  });

  it.each([404, 400])(
    'AK-3.4.3: visar att avgången inte hittades, med länk till dagens avgångar, när API:t svarar %i',
    async (status) => {
      stubApi({
        [list]: jsonResponse(200, [nordvind]),
        'GET /api/public/departures/999999': problemDetails(status),
      });
      renderAt('/departures/999999');

      const alert = await screen.findByRole('alert');
      expect(alert).toHaveTextContent('Avgången hittades inte.');
      expect(within(alert).getByRole('link', { name: 'Till dagens avgångar' })).toHaveAttribute(
        'href',
        '/departures',
      );
    },
  );

  // A new call within the window only adds to the count, so the error is shown at once.
  it('MB-3.2: försöker inte igen när taket för anrop svarar 429 och visar felet direkt', async () => {
    const fetchMock = stubApi({
      [list]: jsonResponse(200, [nordvind]),
      'GET /api/public/departures/101': problemDetails(429),
    });
    renderAt('/departures/101');

    expect(
      await screen.findByText('För många försök. Vänta en stund och försök igen.'),
    ).toBeVisible();
    expect(callsTo(fetchMock, 'GET', '/api/public/departures/101')).toHaveLength(1);
  });

  it('MB-5.2: visar ett meddelande med skriptkod som vanlig text och kör inget skript', async () => {
    const script = '<script>alert(1)</script>';
    stubApi({
      [list]: jsonResponse(200, [nordvind]),
      'GET /api/public/departures/101': jsonResponse(200, {
        ...nordvind,
        messages: [{ text: script, publishedAt: restaurant.publishedAt }],
      }),
    });
    renderAt('/departures/101');

    const shown = await screen.findByText(script);
    expect(shown).toBeVisible();
    expect(shown.textContent).toBe(script);
    expect(shown.children).toHaveLength(0);
    expect(document.querySelectorAll('script')).toHaveLength(0);
  });

  it('visar att det inte finns några avgångar i dag när listan är tom', async () => {
    stubApi({ [list]: jsonResponse(200, []) });
    renderAt('/departures');

    expect(await screen.findByText('Inga avgångar i dag.')).toBeVisible();
  });

  it('visar ett fel med Försök igen när avgångarna inte går att hämta', async () => {
    stubApi({ [list]: problemDetails(500) });
    renderAt('/departures');

    expect(await screen.findByRole('button', { name: 'Försök igen' })).toBeVisible();
  });

  it('V-1 länkar passageraren till avgångssidan', async () => {
    stubApi({});
    renderAt('/login');

    expect(
      await screen.findByRole('link', { name: 'Se meddelanden för din avgång' }),
    ).toHaveAttribute('href', '/departures');
  });
});
