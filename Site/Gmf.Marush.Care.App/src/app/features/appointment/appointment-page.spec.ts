/* eslint-disable @typescript-eslint/no-magic-numbers -- Characterization specs pin literal legacy values. */
import { provideHttpClient, withXhr } from '@angular/common/http';
import { Signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import supportedFaceTreatments from '@shared/models/services/treatments/definitions/face-treatments';
import { TreatmentDefinition } from '@shared/models/services/treatments/treatment-definition';
import { AppointmentPage } from './appointment-page';

/** The page keeps its selection handlers and total protected for its template; the specs drive them the same way. */
interface AppointmentPageSelection {
    totalCost: Signal<number>;
    onToggleSelection: (item: TreatmentDefinition, checked: boolean) => void;
    onRemoveSelection: (item: TreatmentDefinition) => void;
}

const treatment = (name: string) => {
    const found = supportedFaceTreatments.find(definition => definition.name === name);
    if (!found) {
        throw new Error(`The face catalog no longer has "${name}".`);
    }
    return found;
};

const classic = treatment('Klasičan higijenski tretman');
const dermapen = treatment('Dermapen');

/** Stapler writes page metadata into the structured-data script that index.html ships. */
const addIndexStructuredData = () => {
    if (!document.head.querySelector('script[type="application/ld+json"]')) {
        const script = document.createElement('script');
        script.type = 'application/ld+json';
        document.head.appendChild(script);
    }
};

const createPage = () => {
    addIndexStructuredData();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(withXhr())] });
    return TestBed.createComponent(AppointmentPage).componentInstance as unknown as AppointmentPageSelection;
};

const pageWith = (...ticked: TreatmentDefinition[]) => {
    const page = createPage();
    ticked.forEach(definition => page.onToggleSelection(definition, true));
    return page;
};

describe('AppointmentPage booking total', () => {
    it.each([
        { selection: 'nothing', ticked: [], total: 0 },
        { selection: 'Klasičan higijenski tretman (3,500) and Dermapen (6,500)', ticked: [classic, dermapen], total: 10000 },
        { selection: 'Dermapen ticked twice, which is not blocked', ticked: [dermapen, dermapen], total: 13000 }
    ])('totals $total for $selection', ({ ticked, total }) => {
        expect(pageWith(...ticked).totalCost()).toBe(total);
    });

    it('drops the price of an unticked treatment', () => {
        const page = pageWith(classic, dermapen);

        page.onToggleSelection(classic, false);

        expect(page.totalCost()).toBe(6500);
    });

    it('drops the price of a removed treatment', () => {
        const page = pageWith(classic, dermapen);
        page.onToggleSelection(classic, false);

        page.onRemoveSelection(dermapen);

        expect(page.totalCost()).toBe(0);
    });
});
