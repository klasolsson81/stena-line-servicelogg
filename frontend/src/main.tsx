import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { App } from './App';
import './index.css';
import { MISSING_API_URL } from './lib/apiClient';

// apiFetch throws inside TanStack Query, where the view only shows Något gick fel, so a missing
// address is reported here once at start.
if (!import.meta.env.VITE_API_URL) console.error(MISSING_API_URL);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
