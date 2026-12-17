import { Validators } from '@angular/forms';

/** The one rule every phone field follows, matching the API's Customer.PhoneRegex, and the message it shows. */
export class PhoneNumber {
    static readonly pattern = Validators.pattern(/^(?:06\d{7,8}|\+\d{10,13})$/u);
    static readonly validationMessage = $localize`:@@validation.phone.pattern:Telefon mora biti u formatu 06XXXXXXXX ili +XXXXXXXXXXXX`;
}
