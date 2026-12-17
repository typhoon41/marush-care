import { FormControl, FormGroup, Validators } from '@angular/forms';
import { PhoneNumber } from '@shared/models/phone-number';

/** Asked for only while the typed client matches no existing one, so it is disabled until then. */
export class NewClientForm extends FormGroup<{
    name: FormControl<string>;
    surname: FormControl<string>;
    phone: FormControl<string>;
}> {
    private static readonly nameLength = 100;
    private static readonly nameValidators = [Validators.required, Validators.maxLength(NewClientForm.nameLength)];

    constructor() {
        super({
            name: new FormControl('', { nonNullable: true, validators: NewClientForm.nameValidators }),
            surname: new FormControl('', { nonNullable: true, validators: NewClientForm.nameValidators }),
            phone: new FormControl('', { nonNullable: true, validators: [Validators.required, PhoneNumber.pattern] })
        });
        this.disable();
    }
}
