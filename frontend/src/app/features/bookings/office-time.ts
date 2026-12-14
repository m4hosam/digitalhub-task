import { TZDate } from '@date-fns/tz';

const officeZone = 'Africa/Cairo';
export const openingTime = '08:00';
export const closingTime = '20:00';
export const maximumDurationMinutes = 240;

const timeFormatter = new Intl.DateTimeFormat('en-GB', {
  timeZone: officeZone, hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
});
const dayFormatter = new Intl.DateTimeFormat('en-GB', { dateStyle: 'full' });

export function officeToday(now = new Date()): string {
  return dateKey(TZDate.tz(officeZone, now.getTime()));
}

export function dateKey(date: Date): string {
  const year = String(date.getFullYear()).padStart(4, '0');
  return `${year}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function datePickerValue(key: string): Date {
  const [year, month, day] = key.split('-').map(Number);
  const date = new Date(0);
  date.setHours(12, 0, 0, 0);
  date.setFullYear(year, month - 1, day);
  return date;
}

export function isDateKey(key: string | null): key is string {
  return !!key && /^(?!0000)\d{4}-\d{2}-\d{2}$/.test(key) && dateKey(datePickerValue(key)) === key;
}

export function moveDay(key: string, offset: number): string {
  const date = datePickerValue(key);
  date.setDate(date.getDate() + offset);
  return dateKey(date);
}

export function formatDay(key: string): string {
  return dayFormatter.format(datePickerValue(key));
}

export function formatBookingTime(instant: string): string {
  return timeFormatter.format(new Date(instant));
}

export function bookingInstant(key: string, time: string): Date {
  const [year, month, day] = key.split('-').map(Number);
  const [hours, minutes] = time.split(':').map(Number);
  const date = TZDate.tz(officeZone, 0);
  date.setFullYear(year, month - 1, day);
  date.setHours(hours, minutes, 0, 0);
  return new Date(date.getTime());
}

export function timeMinutes(time: string): number {
  if (!/^([01]\d|2[0-3]):[0-5]\d$/.test(time)) {
    return Number.NaN;
  }
  const [hours, minutes] = time.split(':').map(Number);
  return hours * 60 + minutes;
}

export function initialBookingTimes(key: string, now = new Date()): { start: string; end: string } | null {
  const opening = timeMinutes(openingTime);
  const closing = timeMinutes(closingTime);
  const elapsed = now.getTime() - bookingInstant(key, openingTime).getTime();
  const nextMinute = opening + Math.max(0, Math.ceil(elapsed / 60_000));

  if (nextMinute >= closing) {
    return null;
  }

  const nextHalfHour = Math.ceil(nextMinute / 30) * 30;
  const start = nextHalfHour < closing ? nextHalfHour : nextMinute;
  return { start: clockLabel(start), end: clockLabel(Math.min(start + 60, closing)) };
}

export function validateBookingTime(key: string, start: string, end: string, now = new Date()): string | null {
  const startMinute = timeMinutes(start);
  const endMinute = timeMinutes(end);

  if (!Number.isFinite(startMinute) || !Number.isFinite(endMinute)) {
    return 'Enter a valid start time and end time.';
  }
  if (endMinute <= startMinute) {
    return 'End time must be after start time.';
  }
  if (startMinute < timeMinutes(openingTime) || endMinute > timeMinutes(closingTime)) {
    return 'Choose times between 08:00 and 20:00 Cairo time.';
  }
  if (bookingInstant(key, start).getTime() < now.getTime()) {
    return 'Choose a start time in the future.';
  }
  if (endMinute - startMinute > maximumDurationMinutes) {
    return 'A booking can last up to four hours.';
  }
  return null;
}

function clockLabel(minutes: number): string {
  return `${pad(Math.floor(minutes / 60))}:${pad(minutes % 60)}`;
}

function pad(value: number): string {
  return String(value).padStart(2, '0');
}
