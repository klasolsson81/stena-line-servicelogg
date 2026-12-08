import js from '@eslint/js';
import { defineConfig, globalIgnores } from 'eslint/config';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import globals from 'globals';
import tseslint from 'typescript-eslint';

const useApiFetch = 'Anropa API:t med apiFetch i src/lib/apiClient.ts.';

export default defineConfig([
  globalIgnores(['dist', 'coverage']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat['recommended-latest'],
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      globals: globals.browser,
    },
    rules: {
      'no-restricted-syntax': [
        'error',
        {
          selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
          message: 'Visa text från API:t som text i React. dangerouslySetInnerHTML används inte.',
        },
      ],
      'no-restricted-globals': ['error', { name: 'fetch', message: useApiFetch }],
      'no-restricted-properties': [
        'error',
        { object: 'window', property: 'fetch', message: useApiFetch },
        { object: 'globalThis', property: 'fetch', message: useApiFetch },
      ],
    },
  },
  {
    files: ['src/lib/apiClient.ts'],
    rules: { 'no-restricted-globals': 'off' },
  },
]);
