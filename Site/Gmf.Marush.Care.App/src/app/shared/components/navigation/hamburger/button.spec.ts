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

describe('HamburgerButton', () => {
    it('exposes one collapsedChange output, the explicit one shadowing the model change output', () => {
        expect(reflectComponentType(HamburgerButton)?.outputs).toEqual([
            { propName: 'collapsedChange', templateName: 'collapsedChange' }
        ]);
    });

    it('fires both the model and the explicit output on one click', async() => {
        const fixture = TestBed.createComponent(HamburgerButton);
        const fromModel: boolean[] = [];
        const fromOutput: boolean[] = [];
        fixture.componentInstance.collapsed.subscribe(collapsed => fromModel.push(collapsed));
        fixture.componentInstance.collapsedChange.subscribe(collapsed => fromOutput.push(collapsed));
        await fixture.whenStable();

        (fixture.nativeElement as HTMLElement).querySelector('button')?.click();

        expect(fromModel).toEqual([true]);
        expect(fromOutput).toEqual([false, true]);
    });

    it('tells the parent its initial value once on creation', async() => {
        const { host, button } = await renderButton();

        expect(host.received).toEqual([false]);
        expect(button.classList.contains('crossed')).toBe(false);
    });

    it('opens on one click, telling the parent once', async() => {
        const { fixture, host, button } = await renderButton();

        await click(fixture, button);

        expect(host.received).toEqual([false, true]);
        expect(host.collapsed()).toBe(true);
        expect(button.classList.contains('crossed')).toBe(true);
    });

    it('closes on a second click, telling the parent once more', async() => {
        const { fixture, host, button } = await renderButton();
        await click(fixture, button);

        await click(fixture, button);

        expect(host.received).toEqual([false, true, false]);
        expect(host.collapsed()).toBe(false);
    });

    it('opens on Enter, preventing its default, and ignores other keys', async() => {
        const { fixture, host, button } = await renderButton();
        const enter = new KeyboardEvent('keydown', { key: 'Enter', cancelable: true });

        button.dispatchEvent(enter);
        button.dispatchEvent(new KeyboardEvent('keydown', { key: 'Tab', cancelable: true }));
        await fixture.whenStable();

        expect(host.received).toEqual([false, true]);
        expect(enter.defaultPrevented).toBe(true);
    });

    it('labels itself with the opening action while closed', async() => {
        const { button } = await renderButton();

        expect(button.ariaLabel).toBe('Otvori meni');
    });

    it('labels itself with the closing action while open', async() => {
        const { fixture, button } = await renderButton();

        await click(fixture, button);

        expect(button.ariaLabel).toBe('Zatvori meni');
    });
});
