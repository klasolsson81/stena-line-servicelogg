import '@testing-library/jest-dom/vitest';
import { cleanup } from '@testing-library/react';
import { afterEach, beforeEach, vi } from 'vitest';
import { endSession } from '../auth/session';

// jsdom has no layout and no scrollIntoView. Tests that care spy on it.
Element.prototype.scrollIntoView = () => undefined;

beforeEach(() => {
  vi.stubEnv('VITE_API_URL', 'http://localhost:5080');
});

afterEach(() => {
  cleanup();
  endSession();
  localStorage.clear();
  sessionStorage.clear();
  vi.useRealTimers();
  vi.restoreAllMocks();
  vi.unstubAllEnvs();
  vi.unstubAllGlobals();
});
