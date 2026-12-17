import { Signal, computed } from '@angular/core';
import { CalendarDate } from '../calendar-date';
import { CalendarEntry } from '../calendar-entry';
import { TimeInterval } from '../time-interval';
import { EntryFormValue } from './entry-form-value';

/** Whether the edited entry has moved, so a client with an email will be notified. */
export class RescheduleWarning {
    readonly isVisible: Signal<boolean>;

    constructor(editingEntry: Signal<CalendarEntry | null>, formValues: Signal<Partial<EntryFormValue>>) {
        this.isVisible = computed(() => {
            const entry = editingEntry();
            if (!entry?.clientHasEmail) {
                return false;
            }

            const values = formValues();
            return values.date !== CalendarDate.fromIso(entry.date).serbian()
                || !TimeInterval.of(values).equals(TimeInterval.of(entry));
        });
    }
}
