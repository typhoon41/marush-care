/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { signal, type WritableSignal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { NonNullableFormBuilder } from '@angular/forms';
import { buildEntryForm } from './entry-form';
import { MoneySynchronization } from './money-synchronization';

const synchronizedWith = (initialTotal: number) => {
    const total = signal(initialTotal);
    const form = buildEntryForm(TestBed.inject(NonNullableFormBuilder));
    const synchronization = TestBed.runInInjectionContext(() => new MoneySynchronization(total, form));
    TestBed.tick();
    return { total, money: form.controls.money, synchronization };
};

const changeTotal = (total: WritableSignal<number>, value: number) => {
    total.set(value);
    TestBed.tick();
};

const typeMoney = (money: ReturnType<typeof synchronizedWith>['money'], value: number | null) => {
    money.setValue(value);
    money.markAsDirty();
    TestBed.tick();
};

const typedIn = (typed: (number | null)[]) => {
    const synchronized = synchronizedWith(12500);
    typed.forEach(value => typeMoney(synchronized.money, value));
    return synchronized;
};

const openedEntry = (amount?: number) => {
    const opened = synchronizedWith(12500);
    opened.synchronization.reset(amount);
    TestBed.tick();
    opened.money.setValue(amount ?? null);
    return opened;
};

describe('MoneySynchronization', () => {
    it.each([
        { total: 6000, money: 6000 },
        { total: 0, money: null }
    ])('starts at $money for a treatment total of $total', ({ total, money }) => {
        expect(synchronizedWith(total).money.value).toBe(money);
    });

    it('stays empty right after the admin clears the field', () => {
        const { money } = synchronizedWith(12500);
        typeMoney(money, 11000);

        typeMoney(money, null);

        expect(money.value).toBeNull();
    });

    it.each([
        { history: 'untouched', typed: [], newTotal: 18500, state: { value: 18500, pristine: true } },
        { history: 'untouched', typed: [], newTotal: 0, state: { value: null, pristine: true } },
        { history: 'typed', typed: [11000], newTotal: 18500, state: { value: 11000, pristine: false } },
        { history: 'typed and cleared', typed: [11000, null], newTotal: 20000, state: { value: 20000, pristine: true } }
    ])('holds $state.value after the total changes to $newTotal when money is $history', ({ typed, newTotal, state }) => {
        const { total, money } = typedIn(typed);

        changeTotal(total, newTotal);

        expect({ value: money.value, pristine: money.pristine }).toEqual(state);
    });

    it.each([
        { entry: 'an amount differing from the total', amount: 9000, newTotal: 18500, money: 9000 },
        { entry: 'an amount equal to the total', amount: 12500, newTotal: 18500, money: 18500 },
        { entry: 'no amount', amount: undefined, newTotal: 6000, money: 6000 }
    ])('shows $money after the total changes to $newTotal for an entry with $entry', ({ amount, newTotal, money }) => {
        const opened = openedEntry(amount);

        changeTotal(opened.total, newTotal);

        expect(opened.money.value).toBe(money);
    });
});
