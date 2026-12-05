import { afterNextRender, ChangeDetectionStrategy, Component, DOCUMENT, ElementRef, inject, input, viewChild } from '@angular/core';
import { OptionalKeyboardEvent, isAction } from '@shared/functions/keyboard-event';

@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-dialog',
    imports: [],
    templateUrl: './dialog.html',
    styleUrl: './dialog.scss',
    host: { class: 'marush-dialog stretch' }
})
export class Dialog {
    private readonly document = inject(DOCUMENT);

    private readonly dialog = viewChild<ElementRef>('dialog');
    readonly title = input<string>();
    readonly bodyClass = input<string>('');
    readonly footerClass = input<string>('');

    constructor() {
        afterNextRender(() => {
            this.dialog()?.nativeElement.addEventListener('close', () => {
                this.document.body.classList.remove('dialog-open');
            });
        });
    }

    readonly open = () => {
        this.dialog()?.nativeElement.showModal();
        this.document.body.classList.add('dialog-open');
    };

    readonly dismiss = () => {
        this.dialog()?.nativeElement.close();
    };

    protected readonly close = (event?: OptionalKeyboardEvent) => {
        if (isAction(event)) {
            this.dismiss();
        }
    };

    protected readonly onBackdropClick = (event: Event) => {
        if (event.target === this.dialog()?.nativeElement) {
            this.dismiss();
        }
    };
}
