import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { signInAs } from '../test/accounts';
import { jsonResponse } from '../test/http';
import { renderAt } from '../test/renderAt';
import { stubApi } from '../test/fakeApi';

// HandoverNoteDto in the API. 13:32 UTC is 14:32 in Stockholm.
const note = {
  id: 'b3a1c2d4-1111-4222-8333-444455556666',
  text: 'Tekniker bokad till hamnuppehållet kl. 14:00',
  authorName: 'Henrik Berg',
  createdAt: '2026-12-09T13:32:00Z',
};

async function findCard() {
  return within(await screen.findByRole('region', { name: 'Överlämning från förra skiftet' }));
}

describe('Överlämningskortet i översikten (V-2)', () => {
  it('AK-2.2.2: visar den senaste anteckningen med författare och tid överst, ovanför resten av översikten', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');

    const card = await findCard();
    expect(await card.findByText('Tekniker bokad till hamnuppehållet kl. 14:00')).toBeVisible();
    expect(await card.findByText('Henrik Berg, skiftledare · 9 dec. 14:32')).toBeVisible();
    const heading = screen.getByRole('heading', { level: 1, name: 'Översikt för enheten' });
    const region = screen.getByRole('region', { name: 'Överlämning från förra skiftet' });
    expect(heading.compareDocumentPosition(region) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('AK-2.2.3: visar anteckningen också för personal i en terminal', async () => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(200, { ...note, text: 'Skylten är lagad.' }),
    });
    signInAs('Skiftledare');

    renderAt('/');

    expect(await (await findCard()).findByText('Skylten är lagad.')).toBeVisible();
  });

  it('AK-2.2.2: skickar inget enhets-id, eftersom enheten läses ur token', async () => {
    const fetchMock = stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');
    await findCard();

    expect(fetchMock.mock.calls[0]?.[0]).toMatch(/\/api\/handover-notes\/latest$/);
  });

  it('AK-1.2.3: visar att ingen anteckning finns ännu när API:t svarar 204', async () => {
    stubApi({ 'GET /api/handover-notes/latest': new Response(null, { status: 204 }) });
    signInAs('Personal');

    renderAt('/');

    expect(await (await findCard()).findByText('Ingen anteckning ännu.')).toBeVisible();
  });

  it('AK-2.2.4: visar Skriv ny för skiftledaren', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Skiftledare');

    renderAt('/');

    expect((await findCard()).getByRole('link', { name: 'Skriv ny' })).toHaveAttribute(
      'href',
      '/handover-notes/new',
    );
  });

  it('AK-2.2.4: visar inte Skriv ny för personal', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Personal');

    renderAt('/');

    expect((await findCard()).queryByRole('link', { name: 'Skriv ny' })).not.toBeInTheDocument();
  });

  it('har en tryckyta på minst 44 px för Skriv ny', async () => {
    stubApi({ 'GET /api/handover-notes/latest': jsonResponse(200, note) });
    signInAs('Skiftledare');

    renderAt('/');

    expect((await findCard()).getByRole('link', { name: 'Skriv ny' })).toHaveClass('min-h-14');
  });

  it('visar laddning medan anteckningen hämtas', async () => {
    stubApi({ 'GET /api/handover-notes/latest': () => new Promise<Response>(() => undefined) });
    signInAs('Personal');

    renderAt('/');

    expect(await screen.findByRole('status')).toHaveTextContent('Laddar');
  });

  it.each([
    [500, 'Något gick fel på servern.'],
    [403, 'Du har inte behörighet till det här.'],
    [404, 'Det du söker finns inte.'],
  ])('visar felet för %i med Försök igen, och översikten finns kvar', async (status, message) => {
    stubApi({
      'GET /api/handover-notes/latest': jsonResponse(
        status,
        { status },
        'application/problem+json',
      ),
    });
    signInAs('Personal');

    renderAt('/');

    expect(await screen.findByRole('alert')).toHaveTextContent(message);
    expect(screen.getByRole('button', { name: 'Försök igen' })).toBeVisible();
    expect(screen.getByRole('heading', { level: 1, name: 'Översikt för enheten' })).toBeVisible();
  });

  it('visar felet när servern inte går att nå, och hämtar igen med Försök igen', async () => {
    let answer: () => Response | Promise<Response> = () =>
      Promise.reject(new TypeError('Failed to fetch'));
    stubApi({ 'GET /api/handover-notes/latest': () => answer() });
    signInAs('Personal');
    const user = userEvent.setup();
    renderAt('/');
    expect(await screen.findByRole('alert')).toHaveTextContent('Det gick inte att nå servern.');

    answer = () => jsonResponse(200, note);
    await user.click(screen.getByRole('button', { name: 'Försök igen' }));

    expect(await (await findCard()).findByText(note.text)).toBeVisible();
  });
});
