/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { TimeInterval } from './time-interval';

const placementOf = (interval: TimeInterval) => ({
    start: interval.startTime,
    end: interval.endTime,
    range: interval.range(),
    complete: interval.isComplete(),
    startSlot: interval.startSlot(),
    endSlot: interval.endSlot(),
    span: interval.slotSpan(),
    renderedSpan: interval.renderedSpan(),
    classes: interval.positionClasses(),
    orderViolation: interval.hasOrderViolation(),
    durationViolation: interval.hasDurationViolation()
});

describe('TimeInterval', () => {
    it.each([
        {
            start: '18:00',
            end: '22:00',
            behavior: 'fits slots 28..44 with a 16-slot span and no violation',
            placement: {
                range: '18:00-22:00',
                complete: true,
                startSlot: 28,
                endSlot: 44,
                span: 16,
                classes: 'entry-top-28 entry-span-16',
                orderViolation: false,
                durationViolation: false
            }
        },
        {
            start: '17:45',
            end: '22:00',
            behavior: 'exceeds the 16-slot maximum',
            placement: { span: 17, durationViolation: true }
        },
        {
            start: '18:00',
            end: '22:15',
            behavior: 'is not flagged because the end clamps to the grid edge',
            placement: { endSlot: 44, span: 16, durationViolation: false }
        },
        {
            start: '14:10',
            end: '15:10',
            behavior: 'is not flagged although it is off the quarter-hour grid',
            placement: { startSlot: 12, endSlot: 16, orderViolation: false, durationViolation: false }
        },
        {
            start: '12:00',
            end: '12:00',
            behavior: 'is a zero-length order violation drawn one slot high',
            placement: { orderViolation: true, renderedSpan: 1, classes: 'entry-top-4 entry-span-1' }
        },
        {
            start: '13:00',
            end: '12:00',
            behavior: 'is a reversed order violation drawn one slot high',
            placement: { span: -4, orderViolation: true, renderedSpan: 1 }
        },
        {
            start: '09:00',
            end: '23:30',
            behavior: 'clamps to the grid edges outside opening hours',
            placement: { startSlot: 0, endSlot: 44, span: 44, durationViolation: true }
        }
    ])('$start-$end $behavior', ({ start, end, placement }) => {
        expect(placementOf(new TimeInterval(start, end))).toMatchObject(placement);
    });

    it('treats a missing time as incomplete, with NaN slots and no violation', () => {
        const interval = TimeInterval.of({ startTime: '12:00' });

        expect(placementOf(interval)).toMatchObject({
            start: '12:00',
            end: '',
            range: '12:00-',
            complete: false,
            endSlot: Number.NaN,
            classes: 'entry-top-4 entry-span-NaN',
            orderViolation: false,
            durationViolation: false
        });
    });

    it('builds 12:00-13:00 from slot indexes 4 and 8', () => {
        expect(TimeInterval.fromSlots(4, 8).range()).toBe('12:00-13:00');
    });

    it.each([
        { end: '13:00', equal: true },
        { end: '13:15', equal: false }
    ])('compares with 12:00-$end by start and end time as equal: $equal', ({ end, equal }) => {
        expect(TimeInterval.fromSlots(4, 8).equals(new TimeInterval('12:00', end))).toBe(equal);
    });
});
