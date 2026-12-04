/* eslint-disable max-lines-per-function -- Characterization specs keep one describe per unit. */
import { ChangeDetectionStrategy, Component, reflectComponentType, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { HamburgerButton } from './button';

/** Binds the button the way menu.html does, plus a listener that records every change event the parent receives. */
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

type RenderedButton = Awaited<ReturnType<typeof renderButton>>;

const clickTimes = async(rendered: RenderedButton, times: number): Promise<void> => {
    if (times === 0) {
        return;
    }
    rendered.button.click();
    await rendered.fixture.whenStable();
    await clickTimes(rendered, times - 1);
};

/** What the parent and the visitor see: the change events received, the bound value, the cross icon and the label. */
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

    it.each([
        { clicks: 0, state: { received: [false], collapsed: false, crossed: false, label: 'Otvori meni' } },
        { clicks: 1, state: { received: [false, true], collapsed: true, crossed: true, label: 'Zatvori meni' } },
        { clicks: 2, state: { received: [false, true, false], collapsed: false, crossed: false, label: 'Otvori meni' } }
    ])('offers "$state.label" after $clicks clicks, telling the parent once per change', async({ clicks, state }) => {
        const rendered = await renderButton();

        await clickTimes(rendered, clicks);

        expect(stateOf(rendered)).toEqual(state);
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
