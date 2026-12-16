import { signal } from '@angular/core';
import { CalendarEntry } from '../calendar-entry';
import { EntryFormValue } from './entry-form-value';
import { RescheduleWarning } from './reschedule-warning';

const editedEntry = (clientHasEmail: boolean) =>
    Object.assign(new CalendarEntry(), { date: '2031-06-02', startTime: '11:00', endTime: '12:00', clientHasEmail });

const warningFor = (entry: CalendarEntry | null, values: Partial<EntryFormValue>) =>
    new RescheduleWarning(signal(entry), signal(values)).isVisible();

describe('RescheduleWarning', () => {
    it.each([
        { client: 'with an email', clientHasEmail: true, startTime: '16:00', endTime: '17:00', visible: true },
        { client: 'with an email', clientHasEmail: true, startTime: '11:00', endTime: '12:00', visible: false },
        { client: 'without an email', clientHasEmail: false, startTime: '16:00', endTime: '17:00', visible: false }
    ])('is $visible for a client $client at $startTime-$endTime', ({ clientHasEmail, startTime, endTime, visible }) => {
        expect(warningFor(editedEntry(clientHasEmail), { date: '2.6.2031.', startTime, endTime })).toBe(visible);
    });

    it('stays hidden for a new entry', () => {
        expect(warningFor(null, { date: '2.6.2031.', startTime: '16:00', endTime: '17:00' })).toBe(false);
    });
});
