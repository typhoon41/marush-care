/* eslint-disable max-lines-per-function -- One describe per unit. */
import { TestBed } from '@angular/core/testing';
import { IComboBoxItem } from '@shared/components/forms/combobox/item';
import { Clients } from '../../clients/clients';
import { ClientSelection } from './client-selection';
import { EntryForm } from './entry-form';

const existingClient: IComboBoxItem = { value: 'client-id', label: 'Jana Ilić' };

/** Stored names are kept as typed on the client card, inner spaces included. */
const spacedClient: IComboBoxItem = { value: 'spaced-id', label: 'Petra  Novak' };

/** A full search page of other clients containing the name, so the exact client is found only beyond it. */
const firstSearchPage: IComboBoxItem[] = Array.from({ length: Clients.searchPageSize },
    (_, index) => ({ value: `other-${index}`, label: `Jana Ilić-${index}` }));

const openedSelection = (clientName?: string) => {
    // The database collation is case-insensitive, so the stub matches the same way.
    const clients = {
        searchByName: () => Promise.resolve(firstSearchPage),
        findByFullName: (fullName: string) => Promise.resolve(
            [existingClient, spacedClient].filter(item => item.label.toLowerCase() === fullName.toLowerCase()))
    };
    const form = new EntryForm();
    const selection = TestBed.runInInjectionContext(() => new ClientSelection(clients as unknown as Clients, form));
    selection.reset(clientName);
    TestBed.tick();
    return { selection, form };
};

const leaveFieldWith = async(selection: ClientSelection, typed: string) => {
    selection.searchForm.controls.query.setValue(typed);
    await selection.dismissed();
    TestBed.tick();
};

const shownNewClient = (selection: ClientSelection) => ({
    shown: selection.isNew(),
    enabled: selection.newClientForm.enabled,
    name: selection.newClientForm.controls.name.value,
    surname: selection.newClientForm.controls.surname.value
});

describe('ClientSelection', () => {
    it.each([
        { typed: 'Mila Jovanović', name: 'Mila', surname: 'Jovanović' },
        { typed: '  Mila   Jovanović  Lukić ', name: 'Mila', surname: 'Jovanović Lukić' },
        { typed: 'Mila', name: 'Mila', surname: '' }
    ])('asks for a new client named $name $surname when "$typed" matches nobody', async({ typed, name, surname }) => {
        const { selection } = openedSelection();

        await leaveFieldWith(selection, typed);

        expect(shownNewClient(selection)).toEqual({ shown: true, enabled: true, name, surname });
    });

    it.each([
        { typed: 'Jana Ilić', how: 'exactly' },
        { typed: ' jana ilić ', how: 'in other case and spacing' }
    ])('picks the existing client typed $how', async({ typed }) => {
        const { selection, form } = openedSelection();

        await leaveFieldWith(selection, typed);

        expect({ ...shownNewClient(selection), customerId: form.controls.customerId.value })
            .toEqual({ shown: false, enabled: false, name: '', surname: '', customerId: existingClient.value });
    });

    it('picks a client stored with a double space when typed the same way', async() => {
        const { selection, form } = openedSelection();

        await leaveFieldWith(selection, ` ${spacedClient.label} `);

        expect({ shown: selection.isNew(), customerId: form.controls.customerId.value })
            .toEqual({ shown: false, customerId: spacedClient.value });
    });

    it('hides the new client again once an existing client is picked from the list', async() => {
        const { selection } = openedSelection();
        await leaveFieldWith(selection, 'Mila Jovanović');

        selection.searchForm.controls.query.setValue(existingClient.label);
        selection.select(existingClient);
        TestBed.tick();

        expect(shownNewClient(selection)).toEqual({ shown: false, enabled: false, name: '', surname: '' });
    });

    it('picks an existing client again when a picked client is retyped before the field is left', async() => {
        const { selection, form } = openedSelection();
        selection.searchForm.controls.query.setValue(existingClient.label);
        selection.select(existingClient);
        TestBed.tick();

        await leaveFieldWith(selection, ' jana ilić ');

        expect({ ...shownNewClient(selection), customerId: form.controls.customerId.value })
            .toEqual({ shown: false, enabled: false, name: '', surname: '', customerId: existingClient.value });
    });

    it('keeps the client an edited entry or an online request opened with', async() => {
        const { selection } = openedSelection('Petra Novak');

        await leaveFieldWith(selection, 'Petra Novak');

        expect(shownNewClient(selection)).toEqual({ shown: false, enabled: false, name: '', surname: '' });
    });

    it('lets an entry without a new client save without a phone', () => {
        const { form } = openedSelection();
        form.patchValue({ date: '1.6.2031.', startTime: '11:00', endTime: '12:00', customerId: existingClient.value });

        expect(form.valid).toBe(true);
    });

    it('requires a phone in the mobile or international format for a new client', async() => {
        const { selection } = openedSelection();
        await leaveFieldWith(selection, 'Mila Jovanović');

        selection.newClientForm.controls.phone.setValue('0111234567');

        expect(selection.newClientForm.controls.phone.errors).toEqual({ pattern: expect.anything() });
    });
});
