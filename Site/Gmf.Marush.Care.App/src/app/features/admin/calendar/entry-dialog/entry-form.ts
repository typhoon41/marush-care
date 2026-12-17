import { FormControl, FormGroup, Validators } from '@angular/forms';
import { EntryFormValidation } from './entry-form-validation';
import { NewClientForm } from './new-client-form';

export class EntryForm extends FormGroup<{
    date: FormControl<string>;
    startTime: FormControl<string>;
    endTime: FormControl<string>;
    customerId: FormControl<string>;
    appointmentId: FormControl<string>;
    notes: FormControl<string>;
    money: FormControl<number | null>;
    newClient: NewClientForm;
}> {
    constructor() {
        super({
            date: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            startTime: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            endTime: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
            customerId: new FormControl('', { nonNullable: true }),
            appointmentId: new FormControl('', { nonNullable: true }),
            notes: new FormControl('', { nonNullable: true }),
            money: new FormControl<number | null>(null, [Validators.min(0)]),
            newClient: new NewClientForm()
        }, {
            updateOn: 'blur',
            validators: [EntryFormValidation.timeInterval, EntryFormValidation.clientSelection]
        });
    }
}
