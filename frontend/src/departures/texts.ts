// Microcopy from the prototype's V-10 (docs/05-design/prototyp).
export const publicDepartureTexts = {
  title: 'Avgångsinformation',
  route: 'Rutten Göteborg–Frederikshavn',
  chooseToday: (day: string) => `Välj avgång i dag, ${day}`,
  noDepartures: 'Inga avgångar i dag.',
  choose: 'Välj din avgång för att se meddelandena.',
  messagesTitle: 'Meddelanden för din avgång',
  // Read out instead of the arrow between the terminals.
  to: 'till',
  empty: 'Inga serviceavvikelser har publicerats för avgången.',
  published: (time: string) => `Publicerat ${time}`,
  notFound: 'Avgången hittades inte.',
  toToday: 'Till dagens avgångar',
  questions: 'Frågor? Prata med personalen ombord.',
};
