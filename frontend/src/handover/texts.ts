import { apiErrorTitles } from '../lib/apiClient';
import type { Message } from '../components/MessageText';

// Microcopy from the prototype's V-2 and V-6 (docs/05-design/prototyp).
export const handoverCardTexts = {
  title: 'Överlämning från förra skiftet',
  write: 'Skriv ny',
  empty: 'Ingen anteckning ännu.',
  unavailable: 'Anteckningen kan inte visas just nu.',
  saved: 'Anteckningen är sparad och visas överst för nästa skift.',
  // The author is always a shift leader, since only they write notes.
  by: (authorName: string, time: string) => `${authorName}, skiftledare · ${time}`,
};

export const handoverNoteTexts = {
  title: 'Skriv överlämningsanteckning',
  previous: 'Föregående anteckning',
  label: 'Anteckning till nästa skift',
  hint: 'Visas överst i översikten för nästa skift.',
  required: 'Skriv en anteckning för att spara.',
  submit: 'Spara anteckning',
  submitting: 'Sparar …',
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    forbidden: {
      title: 'Du har inte behörighet att skriva överlämningsanteckningen.',
      detail: 'Anteckningen sparades inte.',
    },
    // The note may have reached the server, so trying again at once could save it twice.
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Anteckningen kan ha sparats. Titta i översikten innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara anteckningen.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};
