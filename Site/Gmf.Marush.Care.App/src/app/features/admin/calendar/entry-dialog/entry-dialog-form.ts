import { Signal, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder } from '@angular/forms';
import { IComboBoxItem } from '@shared/components/forms/combobox/item';
import { Clients } from '../../clients/clients';
import { CalendarDate } from '../calendar-date';
import { CalendarEntry } from '../calendar-entry';
import { CalendarEntryRequest } from '../calendar-entry-request';
import { CalendarSelection } from '../calendar-selection';
import { CalendarTimeSlots } from '../calendar-time-slots';
import { PublicAppointment } from '../public-appointment';
import { ClientSelection } from './client-selection';
import { EntryErrors } from './entry-errors';
import { EntryForm, buildEntryForm } from './entry-form';
import { EntryFormValue } from './entry-form-value';
import { MoneySynchronization } from './money-synchronization';
import { RescheduleWarning } from './reschedule-warning';
import { TreatmentSelection } from './treatment-selection';

/** Everything the entry dialog binds to: the form itself and the selections that feed it. */
export class EntryDialogForm {
    private static readonly toPickerDate = (serbianDate: string): Date => {
        if (!serbianDate) {
            return new Date();
        }

        return CalendarDate.fromSerbian(serbianDate).toDate();
    };

    readonly startTimeOptions = CalendarTimeSlots.startOptions;
    readonly endTimeOptions = CalendarTimeSlots.endOptions;
    readonly selectedStartTime = signal<IComboBoxItem | undefined>(undefined);
    readonly selectedEndTime = signal<IComboBoxItem | undefined>(undefined);
    readonly pickerDate = signal<Date | undefined>(undefined);
    readonly saveAttempted = signal(false);

    readonly group: EntryForm;
    readonly clientSelection: ClientSelection;
    readonly treatmentSelection: TreatmentSelection;
    readonly errors: EntryErrors;
    readonly rescheduleWarning: RescheduleWarning;
    private readonly moneySynchronization: MoneySynchronization;

    constructor(formBuilder: NonNullableFormBuilder, clients: Clients, editingEntry: Signal<CalendarEntry | null>) {
        this.group = buildEntryForm(formBuilder);
        this.clientSelection = new ClientSelection(formBuilder, clients, this.group);
        this.treatmentSelection = new TreatmentSelection(formBuilder);
        this.moneySynchronization = new MoneySynchronization(this.treatmentSelection.priceTotal, this.group);

        const values = toSignal(this.group.valueChanges, { initialValue: this.group.value });
        this.rescheduleWarning = new RescheduleWarning(editingEntry, values);
        this.errors = new EntryErrors(this.saveAttempted, this.clientSelection.interacted, values);
    }

    readonly reset = (selection?: CalendarSelection, entry?: CalendarEntry) =>
        this.show(EntryFormValue.for(selection, entry), entry?.clientName, entry?.treatments, entry?.money);

    readonly resetForRequest = (request: PublicAppointment) =>
        this.show(EntryFormValue.forRequest(request), request.clientName, request.treatments, request.money);

    readonly acceptsSave = (): boolean => {
        this.saveAttempted.set(true);
        if (this.group.valid) {
            return true;
        }

        this.group.markAllAsTouched();
        return false;
    };

    readonly toRequest = (): CalendarEntryRequest => {
        const value = this.group.getRawValue();
        return CalendarEntryRequest.from(value, this.treatmentSelection.selectedNames(),
            this.group.controls.newClient.enabled ? value.newClient : undefined);
    };

    private readonly show = (value: EntryFormValue, clientName?: string, treatments: string[] = [], money?: number) => {
        this.group.reset(value);
        this.clientSelection.reset(clientName);
        this.treatmentSelection.reset(treatments);
        this.selectedStartTime.set(CalendarTimeSlots.findOption(value.startTime));
        this.selectedEndTime.set(CalendarTimeSlots.findOption(value.endTime));
        this.pickerDate.set(EntryDialogForm.toPickerDate(value.date));
        this.saveAttempted.set(false);
        this.moneySynchronization.reset(money);
    };
}
