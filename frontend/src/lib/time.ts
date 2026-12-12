// The customer's time zone, also when the phone or the server is set to another (#37).
const dateTime = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  day: 'numeric',
  month: 'short',
  hour: '2-digit',
  minute: '2-digit',
});

// "9 dec. 14:32" for a UTC time from the API.
export function formatDateTime(utc: string): string {
  return dateTime.format(new Date(utc));
}

const day = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  day: 'numeric',
  month: 'short',
});

const dayWithYear = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  day: 'numeric',
  month: 'short',
  year: 'numeric',
});

// "9 dec." for a UTC time from the API, or for a Date.
export function formatDay(utc: string | Date): string {
  return day.format(new Date(utc));
}

// "9 dec. 2026".
export function formatDayWithYear(utc: string | Date): string {
  return dayWithYear.format(new Date(utc));
}

const time = new Intl.DateTimeFormat('sv-SE', {
  timeZone: 'Europe/Stockholm',
  hour: '2-digit',
  minute: '2-digit',
});

// "14:32" for a UTC time from the API.
export function formatTime(utc: string): string {
  return time.format(new Date(utc));
}
