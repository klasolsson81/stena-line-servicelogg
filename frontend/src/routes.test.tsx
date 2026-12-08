import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { describe, expect, it } from 'vitest';
import { createQueryClient } from './lib/queryClient';
import { routes } from './routes';

function renderAt(path: string) {
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  render(
    <QueryClientProvider client={createQueryClient()}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
}

describe('routes', () => {
  it.each([
    ['/', 'Översikt för enheten'],
    ['/problems/new', 'Logga problem'],
    ['/problems/3f2b8c1e-6a4d-4f5e-9b7a-2c1d0e9f8a7b', 'Problemdetalj och redigera'],
    ['/problems/3f2b8c1e-6a4d-4f5e-9b7a-2c1d0e9f8a7b/close', 'Stäng problem'],
    ['/handover-notes/new', 'Skriv överlämningsanteckning'],
    ['/recurring-problems', 'Topp fem återkommande per fartyg'],
    ['/archive', 'Arkiv och sök'],
  ])('visar %s som vyn %s i den gemensamma layouten', async (path, viewName) => {
    renderAt(path);

    expect(await screen.findByRole('heading', { level: 1, name: viewName })).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Huvudmeny' })).toBeInTheDocument();
  });

  it('visar inloggningen utan huvudmenyn', async () => {
    renderAt('/login');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Inloggning' }),
    ).toBeInTheDocument();
    expect(screen.queryByRole('navigation', { name: 'Huvudmeny' })).not.toBeInTheDocument();
  });

  it('visar 404-sidan i den gemensamma layouten för en okänd adress', async () => {
    renderAt('/finns-inte');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Sidan finns inte' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('navigation', { name: 'Huvudmeny' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Till översikten' })).toHaveAttribute('href', '/');
  });
});
