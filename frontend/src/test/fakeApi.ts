import { vi } from 'vitest';

type Handler = Response | (() => Response | Promise<Response>);

// A fetch that answers by "METHOD /path", for views that call more than one endpoint. A call that no handler
// names is a failure in the test, not an answer from a server.
export function stubApi(handlers: Record<string, Handler>) {
  const fetchMock = vi.fn((url: string, init?: RequestInit) => {
    const { pathname } = new URL(url);
    const handler = handlers[`${init?.method ?? 'GET'} ${pathname}`];
    if (!handler)
      return Promise.reject(new Error(`Unexpected call: ${init?.method ?? 'GET'} ${url}`));
    return Promise.resolve(typeof handler === 'function' ? handler() : handler.clone());
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

// The calls to one endpoint, with the JSON body of each.
export function callsTo(fetchMock: ReturnType<typeof vi.fn>, method: string, path: string) {
  return (fetchMock.mock.calls as [string, RequestInit | undefined][])
    .filter(([url, init]) => (init?.method ?? 'GET') === method && new URL(url).pathname === path)
    .map(([, init]) => (init?.body ? (JSON.parse(init.body as string) as unknown) : undefined));
}
