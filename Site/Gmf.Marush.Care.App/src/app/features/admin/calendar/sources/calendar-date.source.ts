/* eslint-disable @typescript-eslint/no-magic-numbers -- Characterization rows pin literal legacy values. */
export class CalendarDateSource {
    static readonly mondays = [
        { day: 'Sunday 2026-11-29', moment: new Date(2026, 10, 29), monday: '2026-11-23' },
        { day: 'Monday 2026-11-23', moment: new Date(2026, 10, 23), monday: '2026-11-23' },
        { day: 'Tuesday 2026-11-24', moment: new Date(2026, 10, 24), monday: '2026-11-23' },
        { day: 'Saturday 2026-11-28 23:59', moment: new Date(2026, 10, 28, 23, 59), monday: '2026-11-23' },
        { day: 'Tuesday 2026-12-01', moment: new Date(2026, 11, 1), monday: '2026-11-30' },
        { day: 'Friday 2027-01-01', moment: new Date(2027, 0, 1), monday: '2026-12-28' }
    ];
}
