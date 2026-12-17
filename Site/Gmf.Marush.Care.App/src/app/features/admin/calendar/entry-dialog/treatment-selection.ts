import { computed, signal } from '@angular/core';
import { IComboBoxItem } from '@shared/components/forms/combobox/item';
import { TreatmentDefinition } from '@shared/models/services/treatments/treatment-definition';
import { TreatmentCatalog } from '../treatment-catalog-search';
import { SearchForm } from './search-form';

export class TreatmentSelection {
    readonly searchForm = new SearchForm();
    readonly selectedNames = signal<string[]>([]);
    readonly search = TreatmentCatalog.searchExcluding(this.selectedNames);
    readonly definitions = computed(() =>
        this.selectedNames().map(name =>
            TreatmentCatalog.findByName(name) ?? new TreatmentDefinition({ title: name, name, duration: 0, price: 0 })));

    readonly priceTotal = computed(() =>
        this.definitions().reduce((sum, { price }) => sum + price, 0));

    readonly select = (item: IComboBoxItem) => {
        if (!this.selectedNames().includes(item.value)) {
            this.selectedNames.update(names => [...names, item.value]);
        }
        this.searchForm.reset();
    };

    readonly remove = (name: string) =>
        this.selectedNames.update(names => names.filter(existing => existing !== name));

    readonly reset = (names: string[]) => {
        this.selectedNames.set(names);
        this.searchForm.reset();
    };
}
