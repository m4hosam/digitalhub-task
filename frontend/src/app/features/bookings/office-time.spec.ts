import { describe, expect, it } from 'vitest';
import { bookingInstant, initialBookingTimes, officeToday, validateBookingTime } from './office-time';

describe('Cairo booking time', () => {
  it('uses the correct UTC instant in summer and winter and at the DST transition', () => {
    expect(bookingInstant('2027-01-15', '08:00').toISOString()).toBe('2027-01-15T06:00:00.000Z');
    expect(bookingInstant('2027-04-30', '08:00').toISOString()).toBe('2027-04-30T05:00:00.000Z');
    expect(bookingInstant('2027-06-15', '08:00').toISOString()).toBe('2027-06-15T05:00:00.000Z');
    expect(officeToday(new Date('2027-06-14T21:15:00Z'))).toBe('2027-06-15');
  });

  it('allows exactly four hours ending at close and rejects invalid ranges', () => {
    const now = new Date('2027-06-15T12:00:00Z');
    expect(validateBookingTime('2027-06-15', '16:00', '20:00', now)).toBeNull();
    expect(validateBookingTime('2027-06-15', '15:59', '20:00', now)).toBe('bookingTooLong');
    expect(validateBookingTime('2027-06-15', '15:00', '15:00', now)).toBe('endTimeBeforeStart');
    expect(validateBookingTime('2027-06-15', '14:59', '17:00', now)).toBe('pastStartTime');
    expect(validateBookingTime('2027-06-15', '19:00', '20:01', now)).toBe('outsideOfficeHours');
  });

  it('offers the last usable minute and stops offering bookings after it', () => {
    expect(initialBookingTimes('2027-06-15', new Date('2027-06-15T16:58:42Z')))
      .toEqual({ start: '19:59', end: '20:00' });
    expect(initialBookingTimes('2027-06-15', new Date('2027-06-15T16:59:42Z'))).toBeNull();
  });
});
