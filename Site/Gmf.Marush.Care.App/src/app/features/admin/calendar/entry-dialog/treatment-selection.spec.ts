/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { TestBed } from '@angular/core/testing';
import { NonNullableFormBuilder } from '@angular/forms';
import { TreatmentSelection } from './treatment-selection';

const retiredTreatment = 'Povučen tretman';
const selectionOf = (...names: string[]) => {
    const selection = new TreatmentSelection(TestBed.inject(NonNullableFormBuilder));
    names.forEach(name => selection.select({ value: name, label: name }));
    return selection;
};
const summaryOf = (selection: TreatmentSelection) => ({ names: selection.selectedNames(), total: selection.priceTotal() });

describe('TreatmentSelection', () => {
    it('counts a treatment missing from the catalog as price 0 and duration 0', () => {
        const selection = selectionOf('Dermapen', retiredTreatment);

        expect({ total: selection.priceTotal(), retired: selection.definitions()[1] }).toEqual({
            total: 6500,
            retired: expect.objectContaining({ title: retiredTreatment, name: retiredTreatment, price: 0, duration: 0 })
        });
    });

    it.each([
        { selected: 'PRX T33 piling and Dermapen', names: ['PRX T33 piling', 'Dermapen'], total: 12500 },
        { selected: 'Klasičan higijenski tretman and Dermapen', names: ['Klasičan higijenski tretman', 'Dermapen'], total: 10000 },
        { selected: 'nothing', names: [], total: 0 }
    ])('totals $total for $selected', ({ names, total }) => {
        expect(selectionOf(...names).priceTotal()).toBe(total);
    });

    it('ignores selecting the same name twice', () => {
        expect(summaryOf(selectionOf('Dermapen', 'Dermapen'))).toEqual({ names: ['Dermapen'], total: 6500 });
    });

    it('recomputes the total after a removal', () => {
        const selection = selectionOf('PRX T33 piling', 'Dermapen');

        selection.remove('Dermapen');

        expect(selection.priceTotal()).toBe(6000);
    });

    it('replaces the selection and its total on a reset', () => {
        const selection = selectionOf('PRX T33 piling', 'Dermapen');
        selection.remove('Dermapen');

        selection.reset(['Klasičan higijenski tretman', retiredTreatment]);

        expect(summaryOf(selection)).toEqual({ names: ['Klasičan higijenski tretman', retiredTreatment], total: 3500 });
    });

    it('clears the search query after each selection', () => {
        const selection = selectionOf();
        selection.searchForm.controls.query.setValue('derm');

        selection.select({ value: 'Dermapen', label: 'Dermapen' });

        expect(selection.searchForm.controls.query.value).toBe('');
    });

    it('leaves already selected treatments out of the search results', async() => {
        const selection = selectionOf();
        const beforeSelection = await selection.search('dermapen');

        selection.select({ value: 'Dermapen', label: 'Dermapen' });

        const results = { before: beforeSelection.map(item => item.value), after: await selection.search('dermapen') };
        expect(results).toEqual({ before: ['Dermapen'], after: [] });
    });
});
