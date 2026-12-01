/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { WorkingWeek } from './working-week';

const weekOfWednesday = () => WorkingWeek.containing(new Date(2026, 10, 25));

describe('WorkingWeek', () => {
    it('starts the week containing Sunday 2026-11-29 on Monday 2026-11-23 and ends it on Saturday', () => {
        const week = WorkingWeek.containing(new Date(2026, 10, 29));

        expect({ start: week.start.iso, last: week.lastDay().iso }).toEqual({ start: '2026-11-23', last: '2026-11-28' });
    });

    it('lists six working days, Monday to Saturday, out of seven', () => {
        const days = {
            working: WorkingWeek.workingDays,
            total: WorkingWeek.totalDays,
            listed: weekOfWednesday().days()
                .map(day => day.iso)
        };

        expect(days).toEqual({
            working: 6,
            total: 7,
            listed: ['2026-11-23', '2026-11-24', '2026-11-25', '2026-11-26', '2026-11-27', '2026-11-28']
        });
    });

    it('moves seven days for the previous and next week', () => {
        const week = weekOfWednesday();

        const starts = { previous: week.previous().start.iso, next: week.next().start.iso, afterNext: week.next().next().start.iso };

        expect(starts).toEqual({ previous: '2026-11-16', next: '2026-11-30', afterNext: '2026-12-07' });
    });

    it.each([
        { week: 'of Wednesday 2026-11-25', moment: new Date(2026, 10, 25), label: '23. nov – 28. nov' },
        { week: 'crossing into 2027', moment: new Date(2026, 11, 30), label: '28. dec – 2. jan' }
    ])('labels the week $week as $label in sr-Latn-RS short dates', ({ moment, label }) => {
        expect(WorkingWeek.containing(moment).label()).toBe(label);
    });
});
