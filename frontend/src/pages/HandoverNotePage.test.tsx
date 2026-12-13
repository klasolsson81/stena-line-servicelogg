import { act, screen } from '@testing-library/react';
import userEvent, { type UserEvent } from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { signInAs } from '../test/accounts';
import { callsTo, stubApi } from '../test/fakeApi';
import { jsonResponse, neverResponds } from '../test/http';
import { renderAt } from '../test/renderAt';

// The example in AK-2.2.2.
const text = 'Tekniker bokad till hamnuppehållet kl. 14:00';

// HandoverNoteDto in the API. 13:32 UTC is 14:32 in Stockholm.
const previous = {
  id: 'b3a1c2d4-1111-4222-8333-444455556666',
  text: 'Hytt 7312 går inte att låsa.',
  authorName: 'Henrik Berg',
  createdAt: '2026-12-08T19:10:00Z',
};
const saved = {
  ...previous,
  id: 'c4b2d3e5-2222-4333-8444-555566667777',
  text,
  createdAt: '2026-12-09T13:32:00Z',
};

const noPreviousNote = new Response(null, { status: 204 });
const latest = 'GET /api/handover-notes/latest';
const create = 'POST /api/handover-notes';

function problemDetails(status: number, body: object = {}) {
  return jsonResponse(status, { status, ...body }, 'application/problem+json');
}

async function openForm() {
  const router = renderAt('/handover-notes/new');
  await screen.findByRole('heading', { level: 1, name: 'Skriv överlämningsanteckning' });
  return router;
}

async function write(user: UserEvent, note = text) {
  await user.type(screen.getByRole('textbox', { name: 'Anteckning till nästa skift' }), note);
}

async function save(user: UserEvent) {
  await user.click(screen.getByRole('button', { name: 'Spara anteckning' }));
}

describe('Skriv överlämningsanteckning (V-6)', () => {
  it('flyttar fokus till rubriken när V-6 öppnas från Skriv ny i översikten', async () => {
    stubApi({ [latest]: jsonResponse(200, previous) });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    renderAt('/');

    await user.click(await screen.findByRole('link', { name: 'Skriv ny' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Skriv överlämningsanteckning' }),
    ).toHaveFocus();
  });

  it('AK-2.2.2: sparar anteckningen utan blanksteg runt, och översikten visar den överst med en bekräftelse', async () => {
    const fetchMock = stubApi({
      [latest]: jsonResponse(200, previous),
      [create]: jsonResponse(201, saved),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user, `  ${text}  `);
    await save(user);

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' }),
    ).toBeVisible();
    expect(callsTo(fetchMock, 'POST', '/api/handover-notes')).toEqual([{ text }]);
    expect(
      await screen.findByText('Anteckningen är sparad och visas överst för nästa skift.'),
    ).toBeVisible();
    expect(
      screen.getByRole('region', { name: 'Överlämning från förra skiftet' }),
    ).toHaveTextContent(text);
    expect(screen.getByText('Henrik Berg, skiftledare · 9 dec. 14:32')).toBeVisible();
  });

  it('AK-2.2.2: visar bekräftelsen en gång, inte igen när man går tillbaka i historiken', async () => {
    stubApi({
      [latest]: jsonResponse(200, previous),
      [create]: jsonResponse(201, saved),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    const router = await openForm();
    await write(user);
    await save(user);
    await screen.findByText('Anteckningen är sparad och visas överst för nästa skift.');

    await user.click(screen.getByRole('link', { name: 'Skriv ny' }));
    await screen.findByRole('heading', { level: 1, name: 'Skriv överlämningsanteckning' });
    await act(() => router.navigate(-1));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Översikt för enheten' }),
    ).toBeVisible();
    expect(
      screen.queryByText('Anteckningen är sparad och visas överst för nästa skift.'),
    ).not.toBeInTheDocument();
  });

  it('AK-2.2.2: visar den nya anteckningen i översikten, inte den gamla, utan att hämta igen', async () => {
    const fetchMock = stubApi({
      [latest]: jsonResponse(200, previous),
      [create]: jsonResponse(201, saved),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    await screen.findByText('Anteckningen är sparad och visas överst för nästa skift.');
    expect(screen.queryByText(previous.text)).not.toBeInTheDocument();
    expect(callsTo(fetchMock, 'GET', '/api/handover-notes/latest')).toHaveLength(1);
  });

  it('AK-2.2.2: visar den föregående anteckningen under formuläret', async () => {
    stubApi({ [latest]: jsonResponse(200, previous) });
    signInAs('Skiftledare');
    await openForm();

    expect(
      await screen.findByRole('heading', { level: 2, name: 'Föregående anteckning' }),
    ).toBeVisible();
    expect(screen.getByText(previous.text)).toBeVisible();
    expect(screen.getByText('Henrik Berg, skiftledare · 8 dec. 20:10')).toBeVisible();
  });

  it('AK-1.2.3: visar ingen föregående anteckning när enheten inte har någon', async () => {
    stubApi({ [latest]: noPreviousNote });
    signInAs('Skiftledare');
    await openForm();

    await vi.waitFor(() => expect(screen.queryByRole('status')).not.toBeInTheDocument());
    expect(
      screen.queryByRole('heading', { name: 'Föregående anteckning' }),
    ).not.toBeInTheDocument();
  });

  it('visar laddning för den föregående anteckningen, och formuläret går att använda medan den hämtas', async () => {
    stubApi({ [latest]: () => new Promise<Response>(() => undefined) });
    signInAs('Skiftledare');
    await openForm();

    expect(await screen.findByRole('status')).toHaveTextContent('Laddar');
    expect(screen.getByRole('textbox', { name: 'Anteckning till nästa skift' })).toBeEnabled();
  });

  it('visar felet när den föregående anteckningen inte går att hämta, och formuläret går ändå att använda', async () => {
    stubApi({ [latest]: problemDetails(500) });
    signInAs('Skiftledare');
    await openForm();

    expect(await screen.findByRole('alert')).toHaveTextContent('Något gick fel på servern.');
    expect(screen.getByRole('textbox', { name: 'Anteckning till nästa skift' })).toBeEnabled();
  });

  it('AK-2.2.2: märker fältet som obligatoriskt, begränsar det till 1 000 tecken och beskriver det med tipset', async () => {
    stubApi({ [latest]: noPreviousNote });
    signInAs('Skiftledare');
    await openForm();

    const field = screen.getByRole('textbox', { name: 'Anteckning till nästa skift' });

    expect(field).toBeRequired();
    expect(field).toHaveAttribute('maxlength', '1000');
    expect(field).toHaveAccessibleDescription('Visas överst i översikten för nästa skift.');
  });

  it('förklarar stjärnan vid fältet som måste fyllas i', async () => {
    stubApi({ [latest]: noPreviousNote });
    signInAs('Skiftledare');
    await openForm();

    expect(screen.getByText('Fält med * måste fyllas i.')).toBeInTheDocument();
  });

  it.each(['', '   \n '])(
    'markerar fältet och skickar inget när anteckningen är tom (%j)',
    async (blank) => {
      const fetchMock = stubApi({ [latest]: noPreviousNote });
      signInAs('Skiftledare');
      const user = userEvent.setup();
      await openForm();

      if (blank) await write(user, blank);
      await save(user);

      const field = screen.getByRole('textbox', { name: 'Anteckning till nästa skift' });
      expect(field).toHaveAttribute('aria-invalid', 'true');
      expect(field).toHaveAccessibleDescription(/Skriv en anteckning för att spara\.$/);
      expect(field).toHaveFocus();
      expect(callsTo(fetchMock, 'POST', '/api/handover-notes')).toEqual([]);
    },
  );

  it('AK-2.2.4: släpper inte in personal, som får 403-sidan utan formulär', async () => {
    stubApi({});
    signInAs('Personal');

    renderAt('/handover-notes/new');

    expect(await screen.findByRole('heading', { level: 1, name: /behörighet/i })).toBeVisible();
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  });

  it('AK-2.2.4: visar att anteckningen inte sparades när API:t svarar 403', async () => {
    stubApi({ [latest]: noPreviousNote, [create]: problemDetails(403) });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Du har inte behörighet att skriva överlämningsanteckningen. Anteckningen sparades inte.',
    );
    expect(screen.getByRole('textbox', { name: 'Anteckning till nästa skift' })).toHaveValue(text);
  });

  it('markerar fältet när API:t nekar texten med 400, med appens egen text', async () => {
    stubApi({
      [latest]: noPreviousNote,
      [create]: problemDetails(400, {
        errors: { Text: ['The field Text must be a string with a maximum length of 1000.'] },
      }),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent('Kontrollera de markerade fälten.');
    expect(
      screen.getByRole('textbox', { name: 'Anteckning till nästa skift' }),
    ).toHaveAccessibleDescription(/Skriv en anteckning för att spara\.$/);
  });

  it('visar att det inte gick att nå servern, behåller texten och flyttar fokus till felet', async () => {
    stubApi({
      [latest]: noPreviousNote,
      [create]: () => Promise.reject(new TypeError('Failed to fetch')),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Det gick inte att nå servern.');
    expect(alert).toHaveFocus();
    expect(screen.getByRole('textbox', { name: 'Anteckning till nästa skift' })).toHaveValue(text);
  });

  it('varnar för att anteckningen kan ha sparats när servern inte svarar i tid', async () => {
    vi.spyOn(AbortSignal, 'timeout').mockImplementation(() =>
      AbortSignal.abort(new DOMException('', 'TimeoutError')),
    );
    // Only the save times out. The previous note is answered.
    vi.stubGlobal(
      'fetch',
      vi.fn((url: string, init: RequestInit) =>
        init.method === 'POST'
          ? neverResponds(url, init)
          : Promise.resolve(new Response(null, { status: 204 })),
      ),
    );
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent(
      'Servern svarade inte i tid. Anteckningen kan ha sparats. Titta i översikten innan du försöker igen.',
    );
    expect(alert).toHaveFocus();
  });

  it('visar ett allmänt fel för 500', async () => {
    stubApi({ [latest]: noPreviousNote, [create]: problemDetails(500) });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Det gick inte att spara anteckningen. Försök igen om en stund.',
    );
  });

  it('skickar inte två gånger vid ett andra tryck medan den första sparas', async () => {
    const fetchMock = stubApi({
      [latest]: noPreviousNote,
      [create]: () => new Promise<Response>(() => undefined),
    });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();
    await write(user);

    await save(user);
    await user.click(screen.getByRole('button', { name: 'Sparar …' }));

    expect(callsTo(fetchMock, 'POST', '/api/handover-notes')).toHaveLength(1);
    expect(screen.getByRole('button', { name: 'Sparar …' })).toHaveAttribute(
      'aria-disabled',
      'true',
    );
  });

  it('en session som går ut (401) leder till inloggningen', async () => {
    stubApi({ [latest]: noPreviousNote, [create]: problemDetails(401) });
    signInAs('Skiftledare');
    const user = userEvent.setup();
    await openForm();

    await write(user);
    await save(user);

    expect(await screen.findByRole('heading', { level: 1, name: 'Logga in' })).toBeVisible();
  });
});
