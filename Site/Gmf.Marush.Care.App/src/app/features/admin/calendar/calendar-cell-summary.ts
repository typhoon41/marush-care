import { CalendarEntry } from './calendar-entry';
import { formatMoney } from './money-formatter';
import { PublicAppointment } from './public-appointment';
import { TimeInterval } from './time-interval';

type BookedPeriod = Pick<CalendarEntry, 'startTime' | 'endTime' | 'clientName' | 'treatmentTitles' | 'money'>;

/** What a grid cell shows for a booked period, whether an admin entry or an online request. */
export class CalendarCellSummary {
    private static readonly entryClass = 'entry-cell clickable stretch';

    /** An entry that started as an online request keeps saying so, on its stripe and in its tooltip. */
    static readonly ofEntry = (entry: CalendarEntry): CalendarCellSummary => {
        if (entry.bookedOnline) {
            return new CalendarCellSummary(entry, entry.notes ?? '', `${CalendarCellSummary.entryClass} booked-online`, 'Onlajn zakazano');
        }

        return new CalendarCellSummary(entry, entry.notes ?? '', CalendarCellSummary.entryClass, '');
    };

    static readonly ofRequest = (request: PublicAppointment): CalendarCellSummary =>
        new CalendarCellSummary(request, request.description ?? '', 'public-appointment-cell clickable stretch', 'Onlajn zahtev');

    readonly timeRange: string;
    readonly positionClasses: string;
    readonly clientName: string;
    readonly hasClientName: boolean;
    readonly treatmentTitles: string[];
    readonly tooltip: string;
    readonly hasMoney: boolean;
    readonly money: string;
    readonly hasNotes: boolean;

    private constructor(booked: BookedPeriod, readonly notes: string, readonly cellClass: string, onlineLabel: string) {
        const interval = TimeInterval.of(booked);
        const details = [booked.clientName, ...booked.treatmentTitles].join('\n');

        this.timeRange = interval.range;
        this.positionClasses = `grid-entry-placeholder ${interval.positionClasses}`;
        this.clientName = booked.clientName;
        this.hasClientName = booked.clientName.length > 0;
        this.treatmentTitles = booked.treatmentTitles;
        this.tooltip = onlineLabel ? `${onlineLabel}: ${details}` : details;
        this.hasMoney = booked.money !== undefined && booked.money !== null;
        this.money = `${formatMoney(booked.money ?? 0)} RSD`;
        this.hasNotes = notes.length > 0;
    }
}
