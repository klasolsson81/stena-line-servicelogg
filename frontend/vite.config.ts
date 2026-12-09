/// <reference types="vitest/config" />
import tailwindcss from '@tailwindcss/vite';
import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

export default defineConfig({
  plugins: [react(), tailwindcss()],
  // Same origin as Frontend:Origin in the API, so CORS lets the calls through.
  server: { port: 5173, strictPort: true },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    // Not the customer's time zone, so a test of Europe/Stockholm fails also on a computer in Sweden.
    env: { TZ: 'UTC' },
  },
});
