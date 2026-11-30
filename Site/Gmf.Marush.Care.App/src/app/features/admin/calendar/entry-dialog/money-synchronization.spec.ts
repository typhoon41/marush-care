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

describe('MoneySynchronization', () => {
    it('starts with the treatment total', () => {
        const { money } = synchronizedWith(6000);

        expect(money.value).toBe(6000);
    });

    it('follows the total while untouched', () => {
        const { total, money } = synchronizedWith(6000);

        changeTotal(total, 12500);

        expect(money.value).toBe(12500);
        expect(money.pristine).toBe(true);
    });

    it('starts empty for a total of 0', () => {
        const { money } = synchronizedWith(0);

        expect(money.value).toBeNull();
    });

    it('empties money when the total drops to 0', () => {
        const { total, money } = synchronizedWith(6500);

        changeTotal(total, 0);

        expect(money.value).toBeNull();
    });

    it('stops following once the admin types an amount', () => {
        const { total, money } = synchronizedWith(12500);
        typeMoney(money, 11000);

        changeTotal(total, 18500);

        expect(money.value).toBe(11000);
    });

    it('stays empty right after the admin clears the field', () => {
        const { money } = synchronizedWith(12500);
        typeMoney(money, 11000);

        typeMoney(money, null);

        expect(money.value).toBeNull();
    });

    it('resumes following on the next total change after the field is cleared', () => {
        const { total, money } = synchronizedWith(12500);
        typeMoney(money, 11000);
        typeMoney(money, null);

        changeTotal(total, 20000);

        expect(money.value).toBe(20000);
        expect(money.pristine).toBe(true);
    });

    it('keeps an existing entry amount that differs from the total', () => {
        const { total, money, synchronization } = synchronizedWith(12500);
        synchronization.reset(9000);
        TestBed.tick();
        money.setValue(9000);

        changeTotal(total, 18500);

        expect(money.value).toBe(9000);
    });

    it('follows the total for an entry whose amount equals it', () => {
        const { total, money, synchronization } = synchronizedWith(12500);
        synchronization.reset(12500);

        changeTotal(total, 18500);

        expect(money.value).toBe(18500);
    });

    it('follows the total for an entry without an amount', () => {
        const { total, money, synchronization } = synchronizedWith(12500);
        synchronization.reset();

        changeTotal(total, 6000);

        expect(money.value).toBe(6000);
    });
});
