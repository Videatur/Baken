const moment = new Intl.DateTimeFormat('en-GB', {
  dateStyle: 'medium',
  timeStyle: 'short',
  timeZone: 'Europe/Brussels',
});
const day = new Intl.DateTimeFormat('en-GB', { dateStyle: 'medium', timeZone: 'Europe/Brussels' });

const minute = 60_000;
const hour = 60 * minute;
const dayLength = 24 * hour;

export const formatMoment = (iso: string) => moment.format(new Date(iso));

export const formatDay = (iso: string) => day.format(new Date(iso));

/** "3 h 20 min", "2 days 4 h": two units are precise enough to act on. */
export function formatDuration(milliseconds: number): string {
  const total = Math.max(0, milliseconds);
  const days = Math.floor(total / dayLength);
  const hours = Math.floor((total % dayLength) / hour);
  const minutes = Math.floor((total % hour) / minute);

  if (days > 0) return `${days} ${days === 1 ? 'day' : 'days'} ${hours} h`;
  return hours > 0 ? `${hours} h ${minutes} min` : `${minutes} min`;
}

/** Value for an <input type="datetime-local">, in the time zone of the browser. */
export function toInputValue(date: Date): string {
  const local = new Date(date.getTime() - date.getTimezoneOffset() * minute);
  return local.toISOString().slice(0, 16);
}

/** The other way around: what the user typed, as the ISO moment the API expects. */
export const fromInputValue = (value: string) => new Date(value).toISOString();
