import { screen, waitFor, within } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { signInAs, signInAsShipShiftLeader } from '../test/accounts';
import { callsTo, stubApi } from '../test/fakeApi';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';

// PassengerMessageDto and ShipDepartureDto in the API. 07:30 in Stockholm is 06:30 UTC.
const visible = {
  id: '6f1c2a3b-1111-4222-8333-444455556666',
  departureId: 101,
  text: 'Restaurangen på däck 7 stänger 30 minuter tidigare i dag.',
  isHidden: false,
  authorName: 'Henrik Berg',
  createdAt: '2026-12-12T07:10:00Z',
  changedByName: null,
  changedAt: null,
};
const hidden = {
  ...visible,
  id: '7a2d3b4c-2222-4333-8444-555566667777',
  text: 'Butiken öppnar 15 minuter senare.',
  isHidden: true,
};
const current = {
  id: 101,
  code: 'AVG-261212-N1',
  from: 'Terminal Göteborg',
  to: 'Terminal Frederikshavn',
  departsAt: '2026-12-12T06:30:00Z',
  arrivesAt: '2026-12-12T09:45:00Z',
  isCurrent: true,
  messages: [visible, hidden],
};
const later = { ...current, id: 102, code: 'AVG-261212-N2', isCurrent: false, messages: [] };

const list = 'GET /api/departures';
const create = 'POST /api/departures/101/messages';
const update = `PUT /api/departures/101/messages/${visible.id}`;
const hide = `POST /api/departures/101/messages/${visible.id}/hide`;

const newText = 'Wifi i loungen på däck 8 fungerar inte just nu.';

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

// The list as the API returns it, with the messages that the test has saved since.
function departuresWith(messages: object[]) {
  return () => jsonResponse(200, [{ ...current, messages }, later]);
}

async function openMessages() {
  signInAsShipShiftLeader();
  renderAt('/messages');
  await screen.findByRole('heading', { level: 1, name: 'Meddelanden till passagerare' });
}

function textbox(name = 'Nytt meddelande till passagerarna') {
  return screen.getByRole('textbox', { name });
}

async function publish(user: UserEvent, text: string) {
  await user.click(textbox());
  await user.paste(text);
  await user.click(screen.getByRole('button', { name: 'Publicera' }));
}

function published() {
  return screen.getByRole('region', { name: /Publicerade på avgången/ });
}

describe('Meddelanden till passagerare (V-9)', () => {
  it('AK-3.3.1: Skiftledaren ombord når V-9 från översikten med ett tryck', async () => {
    stubApi({
      'GET /api/problems': jsonResponse(200, {
        unitType: 'Ship',
        unitId: 1,
        unitName: 'M/S Nordvind',
        currentDeparture: null,
        problems: [],
      }),
      'GET /api/handover-notes/latest': new Response(null, { status: 204 }),
      [list]: departuresWith([visible, hidden]),
    });
    signInAsShipShiftLeader();
    const user = userEvent.setup();
    renderAt('/');

    const menu = await screen.findByRole('navigation', { name: 'Huvudmeny' });
    await user.click(within(menu).getByRole('link', { name: 'Meddelanden' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Meddelanden till passagerare' }),
    ).toBeVisible();
  });

  it('förklarar stjärnan vid fältet som måste fyllas i, som i V-3 till V-6', async () => {
    stubApi({ [list]: departuresWith([]) });
    await openMessages();

    expect(await screen.findByRole('textbox', { name: /Nytt meddelande/ })).toBeRequired();
    expect(screen.getByText('Fält med * måste fyllas i.')).toBeInTheDocument();
  });

  it('AK-3.3.1: visar den pågående avgången och bara de publicerade meddelandena, inte de dolda', async () => {
    stubApi({ [list]: departuresWith([visible, hidden]) });
    await openMessages();

    expect(await screen.findByText(visible.text)).toBeVisible();
    expect(screen.getByText(/12 dec. 07:30 Terminal Göteborg/)).toBeVisible();
    expect(screen.queryByText(hidden.text)).not.toBeInTheDocument();
    expect(published()).toHaveAccessibleName('Publicerade på avgången (1)');
    expect(within(published()).getByText('Publicerat 08:10 av Henrik Berg')).toBeVisible();
  });

  // The shift leader can see what the passengers see (V-10), as in the prototype.
  it('AK-3.3.1: länkar till den pågående avgångens publika sida', async () => {
    stubApi({ [list]: departuresWith([visible]) });
    await openMessages();

    expect(await screen.findByRole('link', { name: 'Visa publika sidan' })).toHaveAttribute(
      'href',
      '/departures/101',
    );
  });

  it('AK-3.3.1: publicerar ett meddelande utan blanksteg runt, och listan visar det', async () => {
    const saved = { ...visible, id: '8b3e4c5d-3333-4444-8555-666677778888', text: newText };
    let messages: object[] = [visible];
    const fetchMock = stubApi({
      [list]: () => departuresWith(messages)(),
      [create]: () => {
        messages = [saved, visible];
        return jsonResponse(201, saved);
      },
    });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText(visible.text);

    await publish(user, `  ${newText}  `);

    expect(await within(published()).findByText(newText)).toBeVisible();
    expect(callsTo(fetchMock, 'POST', '/api/departures/101/messages')).toEqual([{ text: newText }]);
    expect(textbox()).toHaveValue('');
    const status = screen.getByRole('status');
    expect(status).toHaveTextContent('Meddelandet är publicerat och syns på den publika sidan.');
    expect(status).toHaveFocus();
  });

  it('AK-3.3.1: visar hur många tecken som är kvar av 200', async () => {
    stubApi({ [list]: departuresWith([]) });
    const user = userEvent.setup();
    await openMessages();

    expect(await screen.findByText('200 tecken kvar')).toBeVisible();
    await user.type(textbox(), 'Hej');

    expect(screen.getByText('197 tecken kvar')).toBeVisible();
  });

  it('AK-3.3.3: publicerar inte ett meddelande på 201 tecken', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([]) });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText('200 tecken kvar');

    await publish(user, 'a'.repeat(201));

    expect(screen.getByText('1 tecken för mycket')).toBeVisible();
    expect(textbox()).toHaveAttribute('aria-invalid', 'true');
    expect(textbox()).toHaveAccessibleDescription(/1 tecken för mycket/);
    expect(callsTo(fetchMock, 'POST', '/api/departures/101/messages')).toEqual([]);
  });

  // The region is there before the text, so a screen reader reads the count when it appears. The counter of
  // characters left is not read at each key.
  it('AK-3.3.3: läser upp att texten är för lång, men inte räknaren vid varje tangent', async () => {
    stubApi({ [list]: departuresWith([]) });
    const user = userEvent.setup();
    await openMessages();
    const counter = await screen.findByText('200 tecken kvar');
    const live = document.querySelector('[aria-live="polite"]');
    expect(live).toBeInTheDocument();
    expect(counter.closest('[aria-live]')).toBeNull();

    await user.click(textbox());
    await user.paste('a'.repeat(201));

    expect(live).toHaveTextContent('1 tecken för mycket');
  });

  it('AK-3.3.3: visar för många tecken när ett tomt försök följs av för lång text', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([]) });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText('200 tecken kvar');
    await publish(user, '   ');
    expect(screen.getByText('Skriv ett meddelande för att publicera.')).toBeVisible();

    await user.paste('a'.repeat(201));

    expect(screen.getByText('1 tecken för mycket')).toBeVisible();
    expect(screen.queryByText('Skriv ett meddelande för att publicera.')).not.toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
    expect(callsTo(fetchMock, 'POST', '/api/departures/101/messages')).toEqual([]);
  });

  it('AK-3.3.3: publicerar inte ett tomt meddelande', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([]) });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText('200 tecken kvar');

    await publish(user, '   ');

    expect(screen.getByText('Skriv ett meddelande för att publicera.')).toBeVisible();
    expect(textbox()).toHaveFocus();
    expect(callsTo(fetchMock, 'POST', '/api/departures/101/messages')).toEqual([]);
  });

  it('AK-3.3.3: visar valideringsfelet när API:t svarar 400', async () => {
    stubApi({
      [list]: departuresWith([]),
      [create]: problemDetails(400, { errors: { Text: ['The field Text must be a string.'] } }),
    });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText('200 tecken kvar');

    await publish(user, newText);

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(textbox()).toHaveAttribute('aria-invalid', 'true');
  });

  it('AK-3.3.2: ändrar ett publicerat meddelande', async () => {
    const changed = {
      ...visible,
      text: newText,
      changedByName: 'Henrik Berg',
      changedAt: '2026-12-12T07:40:00Z',
    };
    let messages: object[] = [visible];
    const fetchMock = stubApi({
      [list]: () => departuresWith(messages)(),
      [update]: () => {
        messages = [changed];
        return jsonResponse(200, changed);
      },
    });
    const user = userEvent.setup();
    await openMessages();
    const item = (await screen.findByText(visible.text)).closest('li')!;

    await user.click(within(item).getByRole('button', { name: 'Ändra' }));
    const field = textbox('Ändra meddelandet');
    expect(field).toHaveValue(visible.text);
    await user.clear(field);
    await user.paste(newText);
    await user.click(screen.getByRole('button', { name: 'Spara ändring' }));

    expect(await within(published()).findByText(newText)).toBeVisible();
    expect(callsTo(fetchMock, 'PUT', `/api/departures/101/messages/${visible.id}`)).toEqual([
      { text: newText },
    ]);
    expect(
      within(published()).getByText(
        'Publicerat 08:10 av Henrik Berg · ändrat 08:40 av Henrik Berg',
      ),
    ).toBeVisible();
    expect(textbox()).toHaveValue('');
    expect(screen.getByRole('status')).toHaveTextContent('Meddelandet är ändrat.');
  });

  it('AK-3.3.2: Avbryt ändring lämnar meddelandet som det var', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([visible]) });
    const user = userEvent.setup();
    await openMessages();
    const item = (await screen.findByText(visible.text)).closest('li')!;

    await user.click(within(item).getByRole('button', { name: 'Ändra' }));
    await user.click(screen.getByRole('button', { name: 'Avbryt ändring' }));

    expect(textbox()).toHaveValue('');
    expect(textbox()).toHaveFocus();
    expect(callsTo(fetchMock, 'PUT', `/api/departures/101/messages/${visible.id}`)).toEqual([]);
  });

  it('AK-3.3.2: döljer ett meddelande, som då försvinner från listan', async () => {
    let messages: object[] = [visible];
    const fetchMock = stubApi({
      [list]: () => departuresWith(messages)(),
      [hide]: () => {
        messages = [{ ...visible, isHidden: true }];
        return new Response(null, { status: 204 });
      },
    });
    const user = userEvent.setup();
    await openMessages();
    const item = (await screen.findByText(visible.text)).closest('li')!;

    await user.click(within(item).getByRole('button', { name: 'Dölj' }));

    expect(
      await screen.findByText('Inga publicerade meddelanden på avgången.'),
    ).toBeInTheDocument();
    expect(
      callsTo(fetchMock, 'POST', `/api/departures/101/messages/${visible.id}/hide`),
    ).toHaveLength(1);
    const status = screen.getByRole('status');
    expect(status).toHaveTextContent(
      'Meddelandet är dolt och syns inte längre på den publika sidan.',
    );
    expect(status).toHaveFocus();
  });

  it('säger till när avgången inte längre är pågående (409)', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([]), [create]: problemDetails(409) });
    const user = userEvent.setup();
    await openMessages();
    await screen.findByText('200 tecken kvar');

    await publish(user, newText);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Avgången är inte längre pågående.');
    // A reload would log the user out, since the token is only in memory. The view fetches the departures again.
    expect(alert).not.toHaveTextContent(/Ladda om/);
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/api/departures')).toHaveLength(2));
  });

  it('hämtar avgången igen när meddelandet inte längre finns (404)', async () => {
    const fetchMock = stubApi({ [list]: departuresWith([visible]), [hide]: problemDetails(404) });
    const user = userEvent.setup();
    await openMessages();
    const item = (await screen.findByText(visible.text)).closest('li')!;

    await user.click(within(item).getByRole('button', { name: 'Dölj' }));

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Meddelandet finns inte längre på avgången.');
    expect(alert).not.toHaveTextContent(/Ladda om/);
    await waitFor(() => expect(callsTo(fetchMock, 'GET', '/api/departures')).toHaveLength(2));
  });

  it('visar att fartyget saknar pågående avgång när listan är tom', async () => {
    stubApi({ [list]: jsonResponse(200, []) });
    await openMessages();

    expect(await screen.findByText('Fartyget har ingen pågående avgång.')).toBeVisible();
    expect(screen.queryByRole('button', { name: 'Publicera' })).not.toBeInTheDocument();
  });

  // Personal in the test accounts works on a ship, and Skiftledare in a terminal.
  it.each(['Personal', 'Skiftledare'] as const)(
    'AK-3.3.4: %s ser inte länken och får Ingen behörighet',
    async (role) => {
      stubApi({});
      signInAs(role);
      renderAt('/messages');

      expect(
        await screen.findByRole('heading', { level: 1, name: 'Ingen behörighet' }),
      ).toBeInTheDocument();
      const menu = screen.getByRole('navigation', { name: 'Huvudmeny' });
      expect(within(menu).queryByRole('link', { name: 'Meddelanden' })).not.toBeInTheDocument();
    },
  );
});
