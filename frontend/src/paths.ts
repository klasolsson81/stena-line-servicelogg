export const paths = {
  login: '/login',
  overview: '/',
  logProblem: '/problems/new',
  problem: (id: string) => `/problems/${id}`,
  closeProblem: (id: string) => `/problems/${id}/close`,
  newHandoverNote: '/handover-notes/new',
  recurringProblems: '/recurring-problems',
  archive: '/archive',
  passengerMessages: '/messages',
  publicDepartures: '/departures',
  publicDeparture: (id: string) => `/departures/${id}`,
};
