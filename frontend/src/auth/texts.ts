export interface Message {
  title: string;
  detail?: string;
}

export const loginTexts = {
  appName: 'Servicelogg',
  tagline: 'Logg för serviceproblem per avgång',
  title: 'Logga in',
  email: 'E-post',
  password: 'Lösenord',
  submit: 'Logga in',
  submitting: 'Loggar in …',
  noAccount: 'Inget konto? Kontot läggs upp åt dig. Det går inte att registrera sig här.',
  signedOutAfter401: 'Du har loggats ut. Logga in igen.',
  serverStarting: {
    title: 'Servern startar …',
    detail: 'Det kan ta upp till en minut.',
  } satisfies Message,
  required: {
    email: 'Fyll i e-post.',
    password: 'Fyll i lösenord.',
  },
  errors: {
    invalidCredentials: {
      title: 'Fel e-post eller lösenord.',
      detail: 'Kontrollera uppgifterna och försök igen.',
    },
    tooManyAttempts: {
      title: 'För många inloggningsförsök.',
      detail: 'Vänta en stund och försök sedan igen.',
    },
    invalidFields: { title: 'Kontrollera de markerade fälten.' },
    timeout: { title: 'Servern svarade inte i tid.', detail: 'Försök igen om en stund.' },
    network: {
      title: 'Det gick inte att nå servern.',
      detail: 'Kontrollera anslutningen och försök igen.',
    },
    other: { title: 'Det gick inte att logga in.', detail: 'Försök igen om en stund.' },
  } satisfies Record<string, Message>,
};

export const sessionTexts = {
  logOut: 'Logga ut',
  forbidden: {
    title: 'Ingen behörighet',
    detail: 'Din roll har inte tillgång till den här vyn.',
    toStart: 'Till startvyn',
  },
};
