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
