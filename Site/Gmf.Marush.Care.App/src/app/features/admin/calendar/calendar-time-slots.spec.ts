/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { CalendarTimeSlots } from './calendar-time-slots';

describe('CalendarTimeSlots', () => {
    it('counts 44 quarter-hour slots between 11:00 and 22:00', () => {
        const counts = { count: CalendarTimeSlots.count, slots: CalendarTimeSlots.all.length, unset: CalendarTimeSlots.unset };

        expect(counts).toEqual({ count: 44, slots: 44, unset: -1 });
    });

    it.each([
        { slot: 0, time: '11:00' },
        { slot: 10, time: '13:30' },
        { slot: 43, time: '21:45' },
        { slot: 44, time: '22:00' },
        { slot: -1, time: '10:45' }
    ])('starts slot $slot at $time', ({ slot, time }) => {
        expect(CalendarTimeSlots.toTime(slot)).toBe(time);
    });

    it.each([
        { time: '11:00', slot: 0 },
        { time: '13:40', slot: 10 },
        { time: '22:00', slot: 44 },
        { time: '23:00', slot: 48 },
        { time: '10:00', slot: -4 },
        { time: '', slot: Number.NaN }
    ])('maps $time to slot $slot, flooring to the quarter hour', ({ time, slot }) => {
        expect(CalendarTimeSlots.toSlotIndex(time)).toBe(slot);
    });

    it.each([
        { slot: 48, clamped: 44 },
        { slot: -4, clamped: 0 },
        { slot: 10, clamped: 10 },
        { slot: Number.NaN, clamped: Number.NaN }
    ])('clamps slot $slot to $clamped', ({ slot, clamped }) => {
        expect(CalendarTimeSlots.clampToGrid(slot)).toBe(clamped);
    });

    it.each([
        { index: 0, slot: { index: 0, time: '11:00', label: '11:00', endsHour: false } },
        { index: 1, slot: { index: 1, time: '11:15', label: '', endsHour: false } },
        { index: 3, slot: { index: 3, time: '11:45', label: '', endsHour: true } },
        { index: 43, slot: { index: 43, time: '21:45', label: '', endsHour: true } }
    ])('describes slot $index with its label and hour end', ({ index, slot }) => {
        expect(CalendarTimeSlots.all[index]).toEqual(slot);
    });

    it('labels only the 11 full hours', () => {
        expect(CalendarTimeSlots.all.filter(slot => slot.label).length).toBe(11);
    });

    it('offers 44 starts from 11:00 to 21:45', () => {
        const starts = CalendarTimeSlots.startOptions;

        expect({ count: starts.length, first: starts[0], last: starts[43] }).toEqual({
            count: 44, first: { value: '11:00', label: '11:00' }, last: { value: '21:45', label: '21:45' }
        });
    });

    it('offers 44 ends from 11:15 to 22:00', () => {
        const ends = CalendarTimeSlots.endOptions;

        expect({ count: ends.length, first: ends[0], last: ends[43] }).toEqual({
            count: 44, first: { value: '11:15', label: '11:15' }, last: { value: '22:00', label: '22:00' }
        });
    });

    it.each([
        { time: '22:00', option: { value: '22:00', label: '22:00' } },
        { time: '11:00', option: { value: '11:00', label: '11:00' } },
        { time: '22:15', option: undefined },
        { time: '14:10', option: undefined },
        { time: undefined, option: undefined }
    ])('finds the grid option for $time only on an exact quarter-hour boundary', ({ time, option }) => {
        expect(CalendarTimeSlots.findOption(time)).toEqual(option);
    });
});
