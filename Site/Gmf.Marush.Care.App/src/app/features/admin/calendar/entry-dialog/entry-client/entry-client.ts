import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { Autocomplete } from '@shared/components/forms/autocomplete/autocomplete';
import { Input } from '@shared/components/forms/input/input';
import { PhoneNumber } from '@shared/models/phone-number';
import { ClientSelection } from '../client-selection';

@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-entry-client',
    host: { class: 'entry-client' },
    imports: [Autocomplete, Input],
    templateUrl: './entry-client.html',
    styleUrl: './entry-client.scss'
})
export class EntryClient {
    readonly selection = input.required<ClientSelection>();
    readonly missingClient = input.required<boolean>();
    protected readonly phoneValidationMessage = PhoneNumber.validationMessage;
}
