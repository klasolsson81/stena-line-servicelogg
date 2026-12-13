import { QueryClientProvider, useQuery } from '@tanstack/react-query';
import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { apiFetch } from '../lib/apiClient';
import { createQueryClient } from '../lib/queryClient';
import { QueryState } from './QueryState';

interface Problem {
  id: string;
  location: string;
}

function ProblemList({
  timeoutMs,
  errorTexts,
}: {
  timeoutMs?: number;
  errorTexts?: Record<number, string>;
}) {
  const query = useQuery({
    queryKey: ['problems'],
    queryFn: ({ signal }) => apiFetch<Problem[]>('/api/problems', { signal, timeoutMs }),
  });

  return (
    <QueryState
      query={query}
      errorTexts={errorTexts}
      skeleton={<p>Listan laddas</p>}
      isEmpty={(problems) => problems.length === 0}
      empty={<p>Inga öppna problem på enheten.</p>}
    >
      {(problems) => (
        <ul>
          {problems.map((problem) => (
            <li key={problem.id}>{problem.location}</li>
          ))}
        </ul>
      )}
    </QueryState>
  );
}

interface HandoverNote {
  text: string;
}

function LatestHandoverNote() {
  const query = useQuery({
    queryKey: ['handover-notes', 'latest'],
    queryFn: ({ signal }) =>
      apiFetch<HandoverNote | null>('/api/handover-notes/latest', { signal }),
  });

  return (
    <QueryState
      query={query}
      skeleton={<p>Anteckningen laddas</p>}
      empty={<p>Ingen överlämningsanteckning än.</p>}
    >
      {(note) => <p>{note.text}</p>}
    </QueryState>
  );
}

function renderList(props: { timeoutMs?: number; errorTexts?: Record<number, string> } = {}) {
  const queryClient = createQueryClient();
  render(
    <QueryClientProvider client={queryClient}>
      <ProblemList {...props} />
    </QueryClientProvider>,
  );
  return queryClient;
}

function jsonResponse(status: number, body: unknown, contentType = 'application/json') {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': contentType } });
}

const problemDetailsWithStackTrace = {
  type: 'https://tools.ietf.org/html/rfc9110#section-15.6.1',
  title: 'An error occurred while processing your request.',
  status: 500,
  detail:
    'System.NullReferenceException: Object reference not set to an instance of an object.\n' +
    '   at Servicelogg.Api.Services.ProblemService.GetOpenAsync() in C:\\src\\ProblemService.cs:line 42',
};

describe('QueryState', () => {
  it('visar vyns skeleton medan data laddas', () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(() => new Promise<Response>(() => {})),
    );

    renderList();

    expect(screen.getByRole('status')).toHaveTextContent('Laddar');
    expect(screen.getByText('Listan laddas')).toBeInTheDocument();
  });

  it('visar ett begripligt fel utan stacktrace eller rå JSON när API:t svarar med ProblemDetails', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValue(
          jsonResponse(500, problemDetailsWithStackTrace, 'application/problem+json'),
        ),
    );

    renderList();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Något gick fel på servern.');
    expect(document.body).not.toHaveTextContent('NullReferenceException');
    expect(document.body).not.toHaveTextContent('ProblemService.cs');
    expect(document.body).not.toHaveTextContent('{');
  });

  it.each([
    ['nätverksfel', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['400', () => Promise.resolve(jsonResponse(400, { title: 'Bad Request', status: 400 }))],
    ['500', () => Promise.resolve(jsonResponse(500, { title: 'Server Error', status: 500 }))],
  ])('visar felet med knappen Försök igen vid %s', async (_name, respond) => {
    vi.stubGlobal('fetch', vi.fn(respond));

    renderList();

    const alert = await screen.findByRole('alert');
    expect(within(alert).getByRole('button', { name: 'Försök igen' })).toBeInTheDocument();
  });

  it('säger inte att fält är markerade vid 400, eftersom en vy som hämtar saknar fält', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue(jsonResponse(400, { title: 'Bad Request', status: 400 })),
    );

    renderList();

    const alert = await screen.findByRole('alert');
    expect(alert).toHaveTextContent('Det gick inte att hämta uppgifterna.');
    expect(alert).not.toHaveTextContent('markerade fälten');
  });

  it('låter en tom text i errorTexts falla tillbaka på standardtexten, som före 400-lagningen', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValueOnce(jsonResponse(400, { status: 400 }))
        .mockResolvedValue(jsonResponse(500, { status: 500 })),
    );
    const queryClient = renderList({ errorTexts: { 400: '', 500: '' } });

    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Det gick inte att hämta uppgifterna.',
    );

    await act(() => queryClient.refetchQueries());
    expect(await screen.findByRole('alert')).toHaveTextContent('Något gick fel på servern.');
  });

  it('gör ett nytt anrop när Försök igen används', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(jsonResponse(503, { title: 'Service Unavailable', status: 503 }))
      .mockResolvedValueOnce(jsonResponse(200, [{ id: '1', location: 'Hytt 7312' }]));
    vi.stubGlobal('fetch', fetchMock);
    renderList();

    await userEvent.click(await screen.findByRole('button', { name: 'Försök igen' }));

    expect(await screen.findByText('Hytt 7312')).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('visar ett fel i stället för evig laddning när API:t inte svarar inom tidsgränsen', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(
        (_url: string, init: RequestInit) =>
          new Promise<Response>((_resolve, reject) => {
            init.signal?.addEventListener('abort', () => reject(init.signal?.reason));
          }),
      ),
    );

    renderList({ timeoutMs: 20 });

    expect(await screen.findByRole('alert')).toHaveTextContent('Servern svarade inte i tid.');
    expect(screen.queryByRole('status')).not.toBeInTheDocument();
  });

  it('låter data som redan visas ligga kvar när en hämtning i bakgrunden ger 500', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValueOnce(jsonResponse(200, [{ id: '1', location: 'Hytt 7312' }]))
        .mockResolvedValueOnce(jsonResponse(500, { title: 'Server Error', status: 500 })),
    );
    const queryClient = renderList();
    expect(await screen.findByText('Hytt 7312')).toBeInTheDocument();

    await act(() => queryClient.refetchQueries({ queryKey: ['problems'] }));
    // TanStack Query tells the component after a setTimeout of 0, so the test waits one turn.
    await act(() => new Promise((resolve) => setTimeout(resolve, 0)));

    expect(queryClient.getQueryState(['problems'])?.status).toBe('error');
    expect(screen.getByText('Hytt 7312')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('låter fokus stanna på knappen medan Försök igen hämtar', async () => {
    vi.stubGlobal(
      'fetch',
      vi
        .fn()
        .mockResolvedValueOnce(jsonResponse(503, { title: 'Service Unavailable', status: 503 }))
        .mockImplementationOnce(() => new Promise<Response>(() => {})),
    );
    renderList();
    const retry = await screen.findByRole('button', { name: 'Försök igen' });

    await userEvent.click(retry);

    const retrying = await screen.findByRole('button', { name: 'Försöker igen' });
    expect(retrying).toHaveFocus();
    expect(retrying).toHaveAttribute('aria-disabled', 'true');
  });

  it('visar ett tomt resultat som tomt och inte som ett fel', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(jsonResponse(200, [])));

    renderList();

    expect(await screen.findByText('Inga öppna problem på enheten.')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });

  it('visar tomt läge och inget fel när API:t svarar 204', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })));

    render(
      <QueryClientProvider client={createQueryClient()}>
        <LatestHandoverNote />
      </QueryClientProvider>,
    );

    expect(await screen.findByText('Ingen överlämningsanteckning än.')).toBeInTheDocument();
    expect(screen.queryByRole('alert')).not.toBeInTheDocument();
  });
});
