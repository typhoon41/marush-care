/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { CalendarDate } from './calendar-date';

describe('CalendarDate', () => {
    it.each([
        { day: 'Sunday 2026-11-29', moment: new Date(2026, 10, 29), monday: '2026-11-23' },
        { day: 'Monday 2026-11-23', moment: new Date(2026, 10, 23), monday: '2026-11-23' },
        { day: 'Tuesday 2026-11-24', moment: new Date(2026, 10, 24), monday: '2026-11-23' },
        { day: 'Saturday 2026-11-28 23:59', moment: new Date(2026, 10, 28, 23, 59), monday: '2026-11-23' },
        { day: 'Tuesday 2026-12-01', moment: new Date(2026, 11, 1), monday: '2026-11-30' },
        { day: 'Friday 2027-01-01', moment: new Date(2027, 0, 1), monday: '2026-12-28' }
    ])('moves $day back to Monday $monday', ({ moment, monday }) => {
        expect(CalendarDate.mondayOf(moment).iso).toBe(monday);
    });

    it('formats an ISO date in the Serbian form without zero padding', () => {
        expect(CalendarDate.fromIso('2026-03-05').serbian()).toBe('5.3.2026.');
    });

    it.each([
        { serbian: '5.3.2026.', iso: '2026-03-05' },
        { serbian: '25.12.2026', iso: '2026-12-25' }
    ])('reads the Serbian $serbian as $iso', ({ serbian, iso }) => {
        expect(CalendarDate.fromSerbian(serbian).iso).toBe(iso);
    });

    it('builds from a local Date and back to local midnight', () => {
        const date = CalendarDate.fromDate(new Date(2026, 0, 9, 18, 30));

        expect({ iso: date.iso, midnight: date.toDate() }).toEqual({ iso: '2026-01-09', midnight: new Date(2026, 0, 9) });
    });

    it.each([
        { from: '2026-11-30', days: 1, to: '2026-12-01' },
        { from: '2026-03-01', days: -1, to: '2026-02-28' },
        { from: '2028-02-28', days: 1, to: '2028-02-29' }
    ])('adds $days day to $from, giving $to', ({ from, days, to }) => {
        expect(CalendarDate.fromIso(from).addDays(days).iso).toBe(to);
    });

    it.each([
        { moment: 'one second after its midnight', at: new Date(2026, 10, 27, 0, 0, 1), before: true },
        { moment: 'its own midnight', at: new Date(2026, 10, 27), before: false },
        { moment: 'the evening before', at: new Date(2026, 10, 26, 23, 59), before: false }
    ])('compares 2026-11-27 with $moment as before: $before', ({ at, before }) => {
        expect(CalendarDate.fromIso('2026-11-27').isBefore(at)).toBe(before);
    });

    it('formats with the sr-Latn-RS locale', () => {
        expect(CalendarDate.fromIso('2026-11-23').format({ day: 'numeric', month: 'short' })).toBe('23. nov');
    });
});
