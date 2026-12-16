import { FormControl, FormGroup, NonNullableFormBuilder, Validators } from '@angular/forms';
import { phonePattern } from '@features/appointment/request';

const nameLength = 100;

/** Asked for only while the typed client matches no existing one, so it is disabled until then. */
export type NewClientForm = FormGroup<{
    name: FormControl<string>;
    surname: FormControl<string>;
    phone: FormControl<string>;
}>;

export const buildNewClientForm = (formBuilder: NonNullableFormBuilder): NewClientForm => {
    const form = formBuilder.group({
        name: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(nameLength)] }),
        surname: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(nameLength)] }),
        phone: new FormControl('', { nonNullable: true, validators: [Validators.required, phonePattern] })
    });
    form.disable();
    return form;
};
