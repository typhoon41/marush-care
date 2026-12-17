import { Signal, computed, effect, signal, untracked } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { IComboBoxItem } from '@shared/components/forms/combobox/item';
import { Clients } from '../../clients/clients';
import { EntryForm } from './entry-form';
import { NewClient } from './new-client';
import { NewClientForm } from './new-client-form';
import { SearchForm } from './search-form';

/** The entry's client: one picked from the list or typed exactly, or a new one when the typed name matches nobody. */
export class ClientSelection {
    private static readonly sameName = (first: string, second: string) =>
        first.trim().toLowerCase() === second.trim().toLowerCase();

    readonly searchForm = new SearchForm();
    readonly newClientForm: NewClientForm;
    readonly selectedItem = signal<IComboBoxItem | undefined>(undefined);
    readonly interacted = signal(false);
    readonly isNew: Signal<boolean>;
    private readonly queryValue: Signal<string | undefined>;

    /** The client an edited entry or an online request already has, which is never a new one. */
    private readonly openedName = signal('');

    /** Updated only when the field is left, so the new-client fields don't flicker while a name is typed. */
    private readonly settledName = signal('');

    constructor(private readonly clients: Clients, private readonly entryForm: EntryForm) {
        this.newClientForm = entryForm.controls.newClient;
        this.queryValue = toSignal(this.searchForm.controls.query.valueChanges, { initialValue: '' });
        this.isNew = computed(() => {
            const settled = this.settledName();
            return !!settled && !this.selectedItem() && !ClientSelection.sameName(settled, this.openedName());
        });
        effect(() => this.dropStalePick(this.queryValue()));
        effect(() => {
            const typedName = this.isNew() ? this.settledName() : undefined;
            untracked(() => this.showNewClient(typedName));
        });
    }

    readonly search = (query: string) => this.clients.searchByName(query);

    readonly select = (item: IComboBoxItem) => {
        this.selectedItem.set(item);
        this.entryForm.patchValue({ customerId: item.value });
    };

    // The suggestions may not have loaded when the field is left, so an exact name is looked up here as well.
    readonly dismissed = async() => {
        this.interacted.set(true);
        this.dropStalePick(this.searchForm.controls.query.value);
        const typed = this.searchForm.controls.query.value.trim();
        if (typed && !this.selectedItem() && !ClientSelection.sameName(typed, this.openedName())) {
            const match = (await this.clients.searchByName(typed)).find(item => ClientSelection.sameName(item.label, typed));
            if (match) {
                this.searchForm.controls.query.setValue(match.label);
                this.select(match);
            }
        }

        this.settledName.set(typed);
    };

    readonly reset = (clientName?: string) => {
        this.searchForm.reset({ query: clientName ?? '' });
        this.selectedItem.set(undefined);
        this.interacted.set(false);
        this.openedName.set(clientName ?? '');
        this.settledName.set(clientName ?? '');
    };

    // Also called when the field is left: the effect runs on the next change detection, which may come after blur.
    private readonly dropStalePick = (query: string | undefined) => {
        const selected = this.selectedItem();
        if (selected && query !== selected.label) {
            this.selectedItem.set(undefined);
            this.entryForm.patchValue({ customerId: '' });
        }
    };

    // The typed name refills the first name and surname; a phone already entered is kept.
    private readonly showNewClient = (typedName: string | undefined) => {
        if (typedName === undefined) {
            this.newClientForm.reset();
            this.newClientForm.disable();
            return;
        }

        const { name, surname } = NewClient.fromTypedName(typedName);
        this.newClientForm.enable();
        this.newClientForm.patchValue({ name, surname });
    };
}
