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
  viewPublic: 'Visa publika sidan',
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
  meta: (
    published: { at: string; by: string },
    changed: { at: string; by: string | null } | null,
  ) => {
    const line = `Publicerat ${published.at} av ${published.by}`;
    if (!changed) return line;
    return changed.by
      ? `${line} · ändrat ${changed.at} av ${changed.by}`
      : `${line} · ändrat ${changed.at}`;
  },
  // Confirmations after each action, read by a screen reader (role="status").
  publishedDone: 'Meddelandet är publicerat och syns på den publika sidan.',
  editedDone: 'Meddelandet är ändrat.',
  hiddenDone: 'Meddelandet är dolt och syns inte längre på den publika sidan.',
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    notCurrent: {
      title: 'Avgången är inte längre pågående.',
      detail: 'Vyn är uppdaterad med fartygets pågående avgång.',
    },
    forbidden: {
      title: 'Du har inte behörighet att skriva avgångsmeddelanden.',
      detail: 'Meddelandet sparades inte.',
    },
    notFound: {
      title: 'Meddelandet finns inte längre på avgången.',
      detail: 'Listan nedan är uppdaterad.',
    },
    // The message may have reached the server, so trying again at once could publish it twice. A reload would log
    // the user out, since the token is only in memory, so the view fetches the list again instead.
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Meddelandet kan ha sparats. Se efter i listan nedan innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara meddelandet.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};
