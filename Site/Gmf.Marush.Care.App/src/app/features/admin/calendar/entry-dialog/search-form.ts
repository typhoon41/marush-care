import { FormControl, FormGroup } from '@angular/forms';

/** A search field that suggests while typing, so it updates on every change rather than on blur. */
export class SearchForm extends FormGroup<{ query: FormControl<string> }> {
    constructor() {
        super({ query: new FormControl('', { nonNullable: true, updateOn: 'change' }) });
    }
}
