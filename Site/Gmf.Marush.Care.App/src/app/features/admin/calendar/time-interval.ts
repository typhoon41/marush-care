import { CalendarTimeSlots } from './calendar-time-slots';

export class TimeInterval {
    private static readonly slotsInFourHours = 16;
    private static readonly minimalRenderedSpan = 1;

    static readonly of = (span: { startTime?: string; endTime?: string }): TimeInterval =>
        new TimeInterval(span.startTime ?? '', span.endTime ?? '');

    static readonly fromSlots = (startSlot: number, endSlotExclusive: number): TimeInterval =>
        new TimeInterval(CalendarTimeSlots.toTime(startSlot), CalendarTimeSlots.toTime(endSlotExclusive));

    readonly range: string;
    readonly isComplete: boolean;
    readonly startSlot: number;
    readonly endSlot: number;
    readonly slotSpan: number;
    readonly renderedSpan: number;
    readonly positionClasses: string;
    readonly hasOrderViolation: boolean;
    readonly hasDurationViolation: boolean;

    constructor(readonly startTime: string, readonly endTime: string) {
        this.range = `${startTime}-${endTime}`;
        this.isComplete = !!startTime && !!endTime;
        this.startSlot = CalendarTimeSlots.clampToGrid(CalendarTimeSlots.toSlotIndex(startTime));
        this.endSlot = CalendarTimeSlots.clampToGrid(CalendarTimeSlots.toSlotIndex(endTime));
        this.slotSpan = this.endSlot - this.startSlot;
        this.renderedSpan = Math.max(this.slotSpan, TimeInterval.minimalRenderedSpan);
        this.positionClasses = `entry-top-${this.startSlot} entry-span-${this.renderedSpan}`;
        this.hasOrderViolation = this.isComplete && this.slotSpan <= 0;
        this.hasDurationViolation = this.isComplete && this.slotSpan > TimeInterval.slotsInFourHours;
    }

    readonly equals = (other: TimeInterval): boolean =>
        this.startTime === other.startTime && this.endTime === other.endTime;
}
