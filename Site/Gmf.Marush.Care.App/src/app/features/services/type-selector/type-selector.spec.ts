/* eslint-disable @typescript-eslint/no-magic-numbers, max-lines-per-function -- Characterization specs pin literal legacy values in one describe per unit. */
import { ChangeDetectionStrategy, Component, reflectComponentType, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { SelectedService } from '@shared/models/services/treatments/types';
import { TypeSelector } from './type-selector';

/** Binds the selector the way services-page.html does, plus a listener that records every change event the parent receives. */
@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-type-selector-host',
    imports: [TypeSelector],
    template: '<marush-services-type-selector [(selectedService)]="selected" (selectedServiceChange)="record($event)" />'
})
class TypeSelectorHost {
    readonly selected = signal<SelectedService>('');
    readonly received: SelectedService[] = [];
    readonly record = (service: SelectedService) => this.received.push(service);
}

const renderSelector = async() => {
    const fixture = TestBed.createComponent(TypeSelectorHost);
    await fixture.whenStable();
    const services = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll<HTMLElement>('.service-placeholder'));
    return { fixture, host: fixture.componentInstance, services };
};

type RenderedSelector = Awaited<ReturnType<typeof renderSelector>>;

const clickFirstTimes = async(rendered: RenderedSelector, times: number): Promise<void> => {
    if (times === 0) {
        return;
    }
    rendered.services[0].click();
    await rendered.fixture.whenStable();
    await clickFirstTimes(rendered, times - 1);
};

/** What the parent and the visitor see: the change events received, the bound value and which groups are highlighted. */
const stateOf = ({ host, services }: RenderedSelector) => ({
    received: host.received,
    selected: host.selected(),
    active: services.filter(service => service.classList.contains('active')).map(service => services.indexOf(service))
});

describe('TypeSelector', () => {
    it('renders the four service groups in catalog order', async() => {
        const { services } = await renderSelector();

        expect(services.map(service => service.querySelector('h2')?.textContent)).toEqual([
            'Tretmani Lica', 'Kombinacije Tretmana', 'Obrve i Trepavice', 'Tretmani tela'
        ]);
    });

    it('exposes one selectedServiceChange output, the explicit one shadowing the model change output', () => {
        expect(reflectComponentType(TypeSelector)?.outputs).toEqual([
            { propName: 'selectedServiceChange', templateName: 'selectedServiceChange' }
        ]);
    });

    it('fires both the model and the explicit output on one click', async() => {
        const fixture = TestBed.createComponent(TypeSelector);
        fixture.componentRef.setInput('selectedService', '');
        const emitted = { fromModel: [] as SelectedService[], fromOutput: [] as SelectedService[] };
        fixture.componentInstance.selectedService.subscribe(service => emitted.fromModel.push(service));
        fixture.componentInstance.selectedServiceChange.subscribe(service => emitted.fromOutput.push(service));
        await fixture.whenStable();

        (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>('.service-placeholder')?.click();

        expect(emitted).toEqual({ fromModel: ['face'], fromOutput: ['face'] });
    });

    it.each([
        { clicks: 0, state: { received: [], selected: '', active: [] } },
        { clicks: 1, state: { received: ['face'], selected: 'face', active: [0] } },
        { clicks: 2, state: { received: ['face', ''], selected: '', active: [] } }
    ])('selects "$state.selected" after $clicks clicks on the first group, telling the parent once per change', async({ clicks, state }) => {
        const rendered = await renderSelector();

        await clickFirstTimes(rendered, clicks);

        expect(stateOf(rendered)).toEqual(state);
    });

    it('selects on Enter or Space and ignores other keys', async() => {
        const rendered = await renderSelector();
        const [, combination, browsLashes, body] = rendered.services;

        combination.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter' }));
        browsLashes.dispatchEvent(new KeyboardEvent('keydown', { key: ' ' }));
        body.dispatchEvent(new KeyboardEvent('keydown', { key: 'a' }));
        await rendered.fixture.whenStable();

        expect(stateOf(rendered)).toEqual({ received: ['combination', 'browsLashes'], selected: 'browsLashes', active: [2] });
    });
});
