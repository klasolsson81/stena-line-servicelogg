import type { UnitType } from '../auth/session';
import type { Message } from '../components/MessageText';
import { apiErrorTitles } from '../lib/apiClient';
import type { NewProblem, ProblemCategory } from './problem';

export const categoryLabels: Record<ProblemCategory, string> = {
  Cabin: 'Hytt',
  RestaurantAndShop: 'Restaurang/butik',
  Cleaning: 'Städ',
  SignageAndWayfinding: 'Skyltning/hitta',
  TechnologyAndWifi: 'Teknik/wifi',
  Other: 'Övrigt',
};

// Microcopy from the prototype's V-3 (docs/05-design/prototyp).
export const logProblemTexts = {
  title: 'Logga problem',
  loggedOn: {
    Ship: 'Loggas på fartygets pågående avgång.',
    Terminal: 'Loggas på terminalen.',
  } satisfies Record<UnitType, string>,
  labels: {
    category: 'Kategori',
    location: 'Plats',
    severity: 'Svårighetsgrad',
    description: 'Beskrivning',
  } satisfies Record<keyof NewProblem, string>,
  safetyNotice: {
    title: 'Säkerhetsärende? Logga det inte här.',
    detail: 'Rapportera det i den ordinarie säkerhetsrapporteringen.',
  } satisfies Message,
  locationHint: 'T.ex. däck 7, hytt 7312 eller bildäck',
  descriptionHint: 'Skriv inte passagerarens namn eller andra personuppgifter i beskrivningen.',
  requiredNote: 'Fält med * måste fyllas i.',
  submit: 'Spara problem',
  submitting: 'Sparar …',
  required: {
    category: 'Välj kategori.',
    location: 'Fyll i plats.',
    severity: 'Välj svårighetsgrad.',
    description: 'Skriv en kort beskrivning.',
  } satisfies Record<keyof NewProblem, string>,
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    noOngoingDeparture: {
      title: 'Fartyget har ingen pågående avgång.',
      detail: 'Problemet sparades inte. Försök igen när avgången har börjat.',
    },
    forbidden: {
      title: 'Du har inte behörighet att logga problem.',
      detail: 'Problemet sparades inte.',
    },
    // The problem may have reached the server, so trying again at once could log it twice.
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Problemet kan ha sparats. Titta i översikten innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara problemet.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};

export const savedProblemTexts = {
  title: 'Problemet är sparat.',
  // After the severity: "Hytt, Hytt 412."
  what: (category: string, location: string) => `${category}, ${location}.`,
  where: (
    time: string,
    unitName: string,
    departure?: { time: string; from: string; to: string },
  ) =>
    departure
      ? `Loggat ${time} på ${unitName}, avgången ${departure.time} från ${departure.from} till ${departure.to}.`
      : `Loggat ${time} på ${unitName}.`,
};

// Microcopy from the prototype's V-2 (docs/05-design/prototyp).
export const overviewTexts = {
  title: 'Översikt för enheten',
  departure: (time: string) => `Avgång ${time}`,
  // Read between the terminals instead of the arrow.
  to: 'till',
  listTitle: 'Öppna problem',
  order: 'Hög först',
  empty: 'Inga öppna problem på enheten.',
  assignee: (name: string) => `Ansvarig: ${name}`,
  readOnly:
    'Läsläge: du ser alla fartyg och terminaler men kan inte logga, ändra eller stänga problem.',
  logProblem: 'Logga problem',
};
