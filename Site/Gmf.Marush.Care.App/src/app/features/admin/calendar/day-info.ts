import { CalendarDate } from './calendar-date';
import { CalendarEntry } from './calendar-entry';

/** One day column of the week grid, with everything the header needs to render. */
export class DayInfo {
    private static readonly pastEarningsLabel = 'Zarada';
    private static readonly expectedEarningsLabel = 'Očekivana zarada';

    readonly isoDate: string;
    readonly dayName: string;
    readonly fullDayName: string;
    readonly dayDate: string;
    readonly dailyTotal: number;
    readonly isPast: boolean;
    readonly hasEarnings: boolean;
    readonly earningsLabel: string;

    constructor(date: CalendarDate, entries: CalendarEntry[]) {
        this.isoDate = date.iso;
        this.dayName = date.format({ weekday: 'short' });
        this.fullDayName = date.format({ weekday: 'long' });
        this.dayDate = date.format({ day: 'numeric', month: 'numeric' });
        this.dailyTotal = entries
            .filter(entry => entry.date === date.iso)
            .reduce((total, entry) => total + (entry.money ?? 0), 0);

        const today = new Date();
        today.setHours(0, 0, 0, 0);
        this.isPast = date.isBefore(today);
        this.hasEarnings = this.dailyTotal > 0;
        this.earningsLabel = this.isPast ? DayInfo.pastEarningsLabel : DayInfo.expectedEarningsLabel;
    }

    readonly nameFor = (isDesktop: boolean): string => {
        if (isDesktop) {
            return this.fullDayName;
        }

        return this.dayName;
    };
}
