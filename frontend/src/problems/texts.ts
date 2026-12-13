import type { UnitType } from '../auth/session';
import type { Message } from '../components/MessageText';
import { apiErrorTitles } from '../lib/apiClient';
import type { ProblemCategory, ProblemFields, ProblemStatus } from './problem';

export const categoryLabels: Record<ProblemCategory, string> = {
  Cabin: 'Hytt',
  RestaurantAndShop: 'Restaurang/butik',
  Cleaning: 'Städ',
  SignageAndWayfinding: 'Skyltning/hitta',
  TechnologyAndWifi: 'Teknik/wifi',
  Other: 'Övrigt',
};

export const statusLabels: Record<ProblemStatus, string> = {
  Open: 'Öppen',
  Fixed: 'Åtgärdad',
  CannotBeFixedOnboard: 'Kan inte åtgärdas ombord',
};

// The form in V-3 and V-4, with the microcopy from the prototype (docs/05-design/prototyp).
export const problemFormTexts = {
  labels: {
    category: 'Kategori',
    location: 'Plats',
    severity: 'Svårighetsgrad',
    description: 'Beskrivning',
  } satisfies Record<keyof ProblemFields, string>,
  safetyNotice: {
    title: 'Säkerhetsärende? Logga det inte här.',
    detail: 'Rapportera det i den ordinarie säkerhetsrapporteringen.',
  } satisfies Message,
  locationHint: 'T.ex. däck 7, hytt 7312 eller bildäck',
  descriptionHint: 'Skriv inte passagerarens namn eller andra personuppgifter i beskrivningen.',
  required: {
    category: 'Välj kategori.',
    location: 'Fyll i plats.',
    severity: 'Välj svårighetsgrad.',
    description: 'Skriv en kort beskrivning.',
  } satisfies Record<keyof ProblemFields, string>,
};

// Microcopy from the prototype's V-3 (docs/05-design/prototyp).
export const logProblemTexts = {
  title: 'Logga problem',
  loggedOn: {
    Ship: 'Loggas på fartygets pågående avgång.',
    Terminal: 'Loggas på terminalen.',
  } satisfies Record<UnitType, string>,
  submit: 'Spara problem',
  submitting: 'Sparar …',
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
  // B Fält: a High problem that has been open for more than one shift (US-2.3).
  overdue: 'Öppen mer än ett skift',
  empty: 'Inga öppna problem på enheten.',
  assignee: (name: string) => `Ansvarig: ${name}`,
  readOnly:
    'Läsläge: du ser alla fartyg och terminaler men kan inte logga, ändra eller stänga problem.',
  logProblem: 'Logga problem',
};

// V-4, with the microcopy from the prototype (docs/05-design/prototyp).
export const problemPageTexts = {
  title: 'Problem',
  logged: (
    time: string,
    createdBy: string,
    unitName: string,
    departure?: { time: string; from: string; to: string },
  ) =>
    departure
      ? `Loggat ${time} av ${createdBy} på ${unitName}, avgången ${departure.time} från ${departure.from} till ${departure.to}.`
      : `Loggat ${time} av ${createdBy} på ${unitName}.`,
  // What the user may do, shown above the form.
  mayEdit: {
    Ship: 'Du kan rätta problemet under avgången det loggades på.',
    Terminal: 'Du kan rätta problemet i 8 timmar efter att det loggades.',
    shiftLeader: 'Som skiftledare kan du ändra och stänga alla öppna problem på enheten.',
  },
  onlyShiftLeader: {
    Ship: {
      title: 'Bara skiftledaren kan ändra problemet nu.',
      detail: 'Du kan rätta dina egna problem under avgången de loggades på.',
    },
    Terminal: {
      title: 'Bara skiftledaren kan ändra problemet nu.',
      detail: 'Du kan rätta dina egna problem i 8 timmar efter att de loggades.',
    },
  } satisfies Record<UnitType, Message>,
  readOnly: { title: 'Läsläge: du kan inte ändra problem.' } satisfies Message,
  closed: (status: string, note: string | null) =>
    ({ title: `Problemet är stängt: ${status}.`, detail: note ?? undefined }) satisfies Message,
  close: 'Stäng problem',
  submit: 'Spara ändringar',
  submitting: 'Sparar …',
  saved: 'Ändringarna är sparade.',
  notFound: {
    title: 'Problemet hittades inte.',
    detail: 'Det finns inte, eller så ligger det utanför det du kan se.',
  } satisfies Message,
  toOverview: 'Till översikten',
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    forbidden: {
      title: 'Ändringen sparades inte.',
      detail: 'Bara skiftledaren får ändra problemet nu.',
    },
    notFound: {
      title: 'Problemet finns inte längre bland de öppna problemen.',
      detail: 'Det kan ha stängts. Ändringen sparades inte.',
    },
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Ändringen kan ha sparats. Ladda om sidan innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara ändringarna.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};

// V-5, with the microcopy from the prototype (docs/05-design/prototyp).
export const closeProblemTexts = {
  title: 'Stäng problem',
  // Under the place and the description: "Teknik/wifi · 9 dec. 14:32 · Malin Lind".
  reported: (category: string, time: string, createdBy: string) =>
    `${category} · ${time} · ${createdBy}`,
  status: 'Nytt läge',
  // A terminal uses the same statuses (AK-2.1.2), but it is already ashore.
  hints: {
    Fixed: { Ship: 'Felet är åtgärdat.', Terminal: 'Felet är åtgärdat.' },
    CannotBeFixedOnboard: {
      Ship: 'Felet måste åtgärdas i land. Problemet stängs här.',
      Terminal: 'Felet måste åtgärdas av någon annan. Problemet stängs här.',
    },
  } satisfies Record<'Fixed' | 'CannotBeFixedOnboard', Record<UnitType, string>>,
  note: 'Stängningsnotering',
  noteHint: 'Skriv kort vad som gjordes.',
  noteMissing: 'Skriv en kort notering för att stänga.',
  archived: 'Problemet arkiveras och går att söka fram. Inget raderas. Ditt namn och tiden sparas.',
  submit: 'Stäng problem',
  submitting: 'Stänger …',
  cancel: 'Avbryt',
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    forbidden: {
      title: 'Problemet stängdes inte.',
      detail: 'Bara skiftledaren får stänga problem.',
    },
    notFound: {
      title: 'Problemet finns inte längre bland de öppna problemen.',
      detail: 'Det kan redan ha stängts.',
    },
    noOngoingDeparture: {
      title: 'Fartyget har ingen pågående avgång.',
      detail: 'Problemet stängdes inte. Försök igen när avgången har börjat.',
    },
    // The problem may have been closed, so the overview tells.
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Problemet kan ha stängts. Titta i översikten innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att stänga problemet.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};

// The receipt in the overview after V-5 has closed a problem.
export const closedProblemTexts = {
  title: 'Problemet är stängt och arkiverat.',
  // "Åtgärdad: Bytt trasig säkring"
  outcome: (status: string, note: string | null) => (note ? `${status}: ${note}` : status),
};

// The warning in V-3 when an open problem with the same category and place exists (UC-1.A3), with the
// microcopy from the prototype (docs/05-design/prototyp).
export const similarProblemTexts = {
  title: 'Liknande öppet problem finns',
  what: (category: string, location: string) => `${category}, ${location}`,
  loggedBy: (time: string, createdBy: string) => `Loggat ${time} av ${createdBy}`,
  question: 'Vill du ändå spara ett nytt problem?',
  announcement: 'Liknande öppet problem finns. Knappen heter nu Spara ändå.',
  submitAnyway: 'Spara ändå',
  cancel: 'Avbryt',
  cancelled: 'Inget nytt problem sparades. Det liknande problemet finns i listan.',
};

// Who is responsible for a problem, in V-4 (US-2.4), with the microcopy from the prototype
// (docs/05-design/prototyp).
export const assigneeTexts = {
  title: 'Ansvarig',
  none: 'Ingen tilldelad',
  assign: 'Tilldela',
  change: 'Byt ansvarig',
  label: 'Tilldela till',
  hint: (max: number) => `Skriv vem som är ansvarig i fritext, högst ${max} tecken.`,
  placeholder: 't.ex. Tekniker – Nils Dahl',
  missing: 'Skriv vem som är ansvarig.',
  submit: 'Spara ansvarig',
  submitting: 'Sparar …',
  cancel: 'Avbryt',
  saved: (name: string) => `${name} är ansvarig.`,
  errors: {
    invalidFields: { title: apiErrorTitles.invalidFields },
    forbidden: {
      title: 'Ansvarig sparades inte.',
      detail: 'Bara skiftledaren får tilldela ett problem.',
    },
    notFound: {
      title: 'Problemet finns inte längre bland de öppna problemen.',
      detail: 'Det kan ha stängts. Ansvarig sparades inte.',
    },
    timeout: {
      title: apiErrorTitles.timeout,
      detail: 'Ansvarig kan ha sparats. Ladda om sidan innan du försöker igen.',
    },
    network: {
      title: apiErrorTitles.network,
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att spara ansvarig.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};
