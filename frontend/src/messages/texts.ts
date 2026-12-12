import { apiErrorTitles } from '../lib/apiClient';
import type { Message } from '../components/MessageText';

// Microcopy from the prototype's V-9 (docs/05-design/prototyp).
export const passengerMessagesTexts = {
  title: 'Meddelanden till passagerare',
  navLabel: 'Meddelanden',
  departure: (time: string, from: string) => `Avgång ${time} ${from}`,
  // Read out instead of the arrow between the terminals.
  to: 'till',
  publicNotice: 'Meddelandet visas för alla på avgångens publika sida, utan inloggning.',
  newLabel: 'Nytt meddelande till passagerarna',
  editLabel: 'Ändra meddelandet',
  left: (count: number) => `${count} tecken kvar`,
  over: (count: number) => `${count} tecken för mycket`,
  required: 'Skriv ett meddelande för att publicera.',
  publish: 'Publicera',
  publishing: 'Publicerar …',
  saveEdit: 'Spara ändring',
  saving: 'Sparar …',
  cancelEdit: 'Avbryt ändring',
  edit: 'Ändra',
  hide: 'Dölj',
  hiding: 'Döljer …',
  published: (count: number) => `Publicerade på avgången (${count})`,
  empty: 'Inga publicerade meddelanden på avgången.',
  noCurrentDeparture: 'Fartyget har ingen pågående avgång.',
  meta: (published: string, changed: string | null) =>
    changed ? `Publicerat ${published} · ändrat ${changed}` : `Publicerat ${published}`,
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    notCurrent: {
      title: 'Avgången är inte längre pågående.',
      detail: 'Ladda om sidan för att skriva på fartygets nya avgång.',
    },
    forbidden: {
      title: 'Du har inte behörighet att skriva avgångsmeddelanden.',
      detail: 'Meddelandet sparades inte.',
    },
    notFound: {
      title: 'Meddelandet finns inte längre på avgången.',
      detail: 'Ladda om sidan och försök igen.',
    },
    // The message may have reached the server, so trying again at once could publish it twice.
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Meddelandet kan ha sparats. Ladda om sidan innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara meddelandet.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};
