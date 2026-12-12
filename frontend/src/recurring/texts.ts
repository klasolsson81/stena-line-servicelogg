import { windowDays } from './recurringProblem';

// Microcopy from the prototype's V-7 (docs/05-design/prototyp).
export const recurringTexts = {
  title: 'Topp fem återkommande per fartyg',
  readOnly:
    'Läsläge: du ser hela rutten Göteborg–Frederikshavn men kan inte logga, ändra eller stänga problem.',
  period: (from: string, to: string) =>
    `Samma kategori och samma plats senaste ${windowDays} dagarna, ${from}–${to}`,
  shipChoice: 'Fartyg',
  noShips: 'Det finns inga fartyg att välja.',
  table: {
    caption: (ship: string) => `Topp fem återkommande problem på ${ship}`,
    rank: '#',
    category: 'Kategori',
    location: 'Plats',
    count: `Antal senaste ${windowDays} dagarna`,
    lastReported: 'Senast loggad',
    openNow: 'Öppna nu',
    details: 'Detaljer',
    showDetails: 'Visa detaljer',
    hideDetails: 'Dölj detaljer',
  },
  occurrences: {
    caption: (location: string) => `Förekomster av ${location}`,
    departure: 'Avgång',
    severity: 'Svårighetsgrad',
    status: 'Läge',
    text: 'Beskrivning eller stängningsnotering',
    to: 'till',
    showAll: (count: number) => `Visa alla ${count} förekomster`,
  },
  empty: {
    title: (ship: string) =>
      `Inga återkommande problem på ${ship} de senaste ${windowDays} dagarna.`,
    detail: 'Inget problem har loggats mer än en gång med samma kategori och plats.',
  },
  explanation: `Återkommande betyder samma kategori och samma plats minst två gånger inom ${windowDays} dagar. Platsen jämförs utan mellanslag i början och slutet och utan skillnad på stora och små bokstäver. Både öppna och stängda problem räknas, även ”Kan inte åtgärdas ombord”.`,
};
