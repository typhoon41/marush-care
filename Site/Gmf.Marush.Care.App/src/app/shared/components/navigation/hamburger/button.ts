import { ChangeDetectionStrategy, Component, computed, model } from '@angular/core';
import { OptionalKeyboardEvent, isAction } from '@shared/functions/keyboard-event';

@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-hamburger-button',
    imports: [],
    templateUrl: './button.html',
    styleUrl: './button.scss'
})
export class HamburgerButton {
    readonly collapsed = model(false);

    private readonly buttonShrinked = $localize`:@@content.menu.open:Otvori meni`;
    private readonly buttonCollapsed = $localize`:@@content.menu.close:Zatvori meni`;
    protected readonly buttonDescription = computed(() => this.collapsed() ? this.buttonCollapsed : this.buttonShrinked);

    protected readonly toggle = (event?: OptionalKeyboardEvent) => {
        if (isAction(event)) {
            event?.preventDefault();
            this.collapsed.set(!this.collapsed());
        }
    };
}
