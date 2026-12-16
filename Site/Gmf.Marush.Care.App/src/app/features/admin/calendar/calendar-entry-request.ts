import { EntryFormValue } from './entry-dialog/entry-form-value';
import { NewClient } from './entry-dialog/new-client';

export class CalendarEntryRequest {
    static readonly from = (formValue: EntryFormValue, treatments: string[], newClient?: NewClient): CalendarEntryRequest =>
        Object.assign(new CalendarEntryRequest(), {
            date: formValue.date,
            startTime: formValue.startTime,
            endTime: formValue.endTime,
            customerId: formValue.customerId || undefined,
            appointmentId: formValue.appointmentId || undefined,
            notes: formValue.notes || undefined,
            money: formValue.money ?? undefined,
            newClient,
            treatments
        });

    date: string = '';
    startTime: string = '';
    endTime: string = '';
    customerId?: string;
    appointmentId?: string;
    notes?: string;
    money?: number;
    treatments: string[] = [];
    newClient?: NewClient;
}
