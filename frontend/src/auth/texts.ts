import type { Message } from '../components/MessageText';
import { apiErrorTitles } from '../lib/apiClient';

export const loginTexts = {
  appName: 'Servicelogg',
  tagline: 'Logg för serviceproblem per avgång',
  title: 'Logga in',
  email: 'E-post',
  password: 'Lösenord',
  submit: 'Logga in',
  submitting: 'Loggar in …',
  noAccount: 'Inget konto? Kontot läggs upp åt dig. Det går inte att registrera sig här.',
  passenger: 'Är du passagerare?',
  publicDepartures: 'Se meddelanden för din avgång',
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
    // The same text for every 401, also for a locked account, so it says nothing about the account.
    invalidCredentials: {
      title: 'Fel e-post eller lösenord.',
      detail:
        'Kontrollera uppgifterna. Efter flera fel försök spärras inloggningen i några minuter.',
    },
    tooManyAttempts: {
      title: 'För många inloggningsförsök.',
      detail: 'Vänta en stund och försök sedan igen.',
    },
    invalidFields: { title: apiErrorTitles.invalidFields },
    timeout: { title: apiErrorTitles.timeout, detail: 'Försök igen om en stund.' },
    network: {
      title: apiErrorTitles.network,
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
