/* eslint-disable max-lines-per-function -- Characterization specs keep one describe per unit. */
import { ChangeDetectionStrategy, Component, reflectComponentType, signal } from '@angular/core';
import { type ComponentFixture, TestBed } from '@angular/core/testing';
import { HamburgerButton } from './button';

// Binds the button the way menu.html does, plus a listener that records every change event the parent receives.
@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-hamburger-host',
    imports: [HamburgerButton],
    template: '<marush-hamburger-button [(collapsed)]="collapsed" (collapsedChange)="record($event)" />'
})
class HamburgerHost {
    readonly collapsed = signal(false);
    readonly received: boolean[] = [];
    readonly record = (collapsed: boolean) => this.received.push(collapsed);
}

const renderButton = async() => {
    const fixture = TestBed.createComponent(HamburgerHost);
    await fixture.whenStable();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button') as HTMLButtonElement;
    return { fixture, host: fixture.componentInstance, button };
};

const click = async(fixture: ComponentFixture<unknown>, button: HTMLButtonElement) => {
    button.click();
    await fixture.whenStable();
};

type RenderedButton = Awaited<ReturnType<typeof renderButton>>;

// What the parent and the visitor see: the change events received, the bound value, the cross icon and the label.
const stateOf = ({ host, button }: RenderedButton) => ({
    received: host.received,
    collapsed: host.collapsed(),
    crossed: button.classList.contains('crossed'),
    label: button.ariaLabel
});

describe('HamburgerButton', () => {
    it('exposes one collapsedChange output, the explicit one shadowing the model change output', () => {
        expect(reflectComponentType(HamburgerButton)?.outputs).toEqual([
            { propName: 'collapsedChange', templateName: 'collapsedChange' }
        ]);
    });

    it('fires both the model and the explicit output on one click', async() => {
        const fixture = TestBed.createComponent(HamburgerButton);
        const emitted = { fromModel: [] as boolean[], fromOutput: [] as boolean[] };
        fixture.componentInstance.collapsed.subscribe(collapsed => emitted.fromModel.push(collapsed));
        fixture.componentInstance.collapsedChange.subscribe(collapsed => emitted.fromOutput.push(collapsed));
        await fixture.whenStable();

        (fixture.nativeElement as HTMLElement).querySelector('button')?.click();

        expect(emitted).toEqual({ fromModel: [true], fromOutput: [false, true] });
    });

    it('tells the parent its initial value once on creation and offers to open', async() => {
        const rendered = await renderButton();

        expect(stateOf(rendered)).toEqual({ received: [false], collapsed: false, crossed: false, label: 'Otvori meni' });
    });

    it('opens on one click, telling the parent once and offering to close', async() => {
        const rendered = await renderButton();

        await click(rendered.fixture, rendered.button);

        expect(stateOf(rendered)).toEqual({ received: [false, true], collapsed: true, crossed: true, label: 'Zatvori meni' });
    });

    it('closes on a second click, telling the parent once more', async() => {
        const rendered = await renderButton();
        await click(rendered.fixture, rendered.button);

        await click(rendered.fixture, rendered.button);

        expect(stateOf(rendered)).toEqual({ received: [false, true, false], collapsed: false, crossed: false, label: 'Otvori meni' });
    });

    it('opens on Enter, preventing its default, and ignores other keys', async() => {
        const { fixture, host, button } = await renderButton();
        const enter = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });

        button.dispatchEvent(enter);
        button.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', cancelable: true }));
        await fixture.whenStable();

        expect({ received: host.received, prevented: enter.defaultPrevented }).toEqual({ received: [false, true], prevented: true });
    });
});
