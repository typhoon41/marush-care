/* eslint-disable @typescript-eslint/no-magic-numbers -- Characterization specs pin literal legacy values. */
import { TimeIntervalSource } from './sources/time-interval.source';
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
    it.each(TimeIntervalSource.placements)('$start-$end $behavior', ({ start, end, placement }) => {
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
