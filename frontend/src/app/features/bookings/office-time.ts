import { TZDate } from '@date-fns/tz';
import type { Language } from '../../core/i18n/i18n';

const officeZone = 'Africa/Cairo';
export const openingTime = '08:00';
export const closingTime = '20:00';
export const maximumDurationMinutes = 240;
export const clockPattern = /^(?:[01]\d|2[0-3]):[0-5]\d$/;

const timeOptions: Intl.DateTimeFormatOptions = {
  timeZone: officeZone, hour: '2-digit', minute: '2-digit', hourCycle: 'h23',
};
const timeFormatters = {
  en: new Intl.DateTimeFormat('en-GB', timeOptions),
  ar: new Intl.DateTimeFormat('ar-EG', timeOptions),
};
const dayFormatters = {
  en: new Intl.DateTimeFormat('en-GB', { dateStyle: 'full' }),
  ar: new Intl.DateTimeFormat('ar-EG', { dateStyle: 'full', calendar: 'gregory' }),
};

export type BookingTimeError = 'invalidBookingTime' | 'endTimeBeforeStart' | 'outsideOfficeHours'
  | 'pastStartTime' | 'bookingTooLong';

export interface BookingTimes {
  start: string;
  end: string;
}

export function officeToday(now = new Date()): string {
  return dateKey(TZDate.tz(officeZone, now.getTime()));
}

export function dateKey(date: Date): string {
  const year = String(date.getFullYear()).padStart(4, '0');
  return `${year}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/**
 * Converts a yyyy-MM-dd key to a local Date for the date picker. Noon keeps the day stable
 * across daylight-saving shifts; setFullYear avoids the Date constructor mapping years 0-99 to 19xx.
 */
export function datePickerValue(key: string): Date {
  const [year, month, day] = key.split('-').map(Number);
  const date = new Date(0);
  date.setHours(12, 0, 0, 0);
  date.setFullYear(year, month - 1, day);
  return date;
}

/** True for a real calendar date in yyyy-MM-dd form (year 0000 excluded; round-trip rejects e.g. 2026-02-30). */
export function isDateKey(key: string | null): key is string {
  return !!key && /^(?!0000)\d{4}-\d{2}-\d{2}$/.test(key) && dateKey(datePickerValue(key)) === key;
}

export function moveDay(key: string, offset: number): string {
  const date = datePickerValue(key);
  date.setDate(date.getDate() + offset);
  return dateKey(date);
}

export function formatDay(key: string, language: Language = 'en'): string {
  return dayFormatters[language].format(datePickerValue(key));
}

export function formatBookingTime(instant: string, language: Language = 'en'): string {
  return timeFormatters[language].format(new Date(instant));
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
  if (!clockPattern.test(time)) {
    return Number.NaN;
  }
  const [hours, minutes] = time.split(':').map(Number);
  return hours * 60 + minutes;
}

export function initialBookingTimes(key: string, now = new Date()): BookingTimes | null {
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

export function validateBookingTime(key: string, start: string, end: string, now = new Date()): BookingTimeError | null {
  const startMinute = timeMinutes(start);
  const endMinute = timeMinutes(end);

  if (!Number.isFinite(startMinute) || !Number.isFinite(endMinute)) {
    return 'invalidBookingTime';
  }
  if (endMinute <= startMinute) {
    return 'endTimeBeforeStart';
  }
  if (startMinute < timeMinutes(openingTime) || endMinute > timeMinutes(closingTime)) {
    return 'outsideOfficeHours';
  }
  if (bookingInstant(key, start).getTime() < now.getTime()) {
    return 'pastStartTime';
  }
  if (endMinute - startMinute > maximumDurationMinutes) {
    return 'bookingTooLong';
  }
  return null;
}

function clockLabel(minutes: number): string {
  return `${pad(Math.floor(minutes / 60))}:${pad(minutes % 60)}`;
}

function pad(value: number): string {
  return String(value).padStart(2, '0');
}
