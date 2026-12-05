import { ChangeDetectionStrategy, Component, DOCUMENT, ElementRef, effect, inject, input, signal, viewChild } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { isCancel } from '@shared/functions/keyboard-event';
import Language from '@shared/models/language';
import AirDatepicker, { AirDatepickerOptions } from 'air-datepicker';
import { Field } from '../field';

@Component({
    changeDetection: ChangeDetectionStrategy.OnPush,
    selector: 'marush-date-picker',
    imports: [ReactiveFormsModule],
    templateUrl: './date-picker.html',
    styleUrl: './date-picker.scss'
})
export class DatePicker extends Field {
    private readonly document = inject(DOCUMENT);

    readonly form = input.required<FormGroup>();
    readonly control = input<FormControl | undefined>(undefined);
    readonly name = input.required<string | number>();
    readonly placeholder = input<string>('');
    readonly validation = input<string[]>(['required']);
    readonly startDate = input<Date | undefined>();
    readonly selectedDate = input<Date | undefined>(undefined);
    private readonly date = viewChild<ElementRef<HTMLInputElement>>('date');
    private readonly datePicker = signal<AirDatepicker | undefined>(undefined);

    constructor() {
        super();
        effect(() => {
            const picker = this.datePicker();
            const selectedDate = this.selectedDate();
            if (picker && selectedDate) {
                picker.selectDate(selectedDate, { silent: true, updateTime: false });
                picker.setViewDate(selectedDate);
            }
        });
    }

    protected readonly showDatePicker = () => {
        if (!this.datePicker()) {
            // eslint-disable-next-line @typescript-eslint/no-non-null-assertion
            this.datePicker.set(new AirDatepicker(this.date()!.nativeElement, this.datePickerOptions()));
            this.datePicker()?.show();
        }
    };

    protected readonly onKey = (event: KeyboardEvent) => {
        const picker = this.datePicker();
        if (isCancel(event) && picker?.visible) {
            event.preventDefault();
            picker.hide();
        }
    };

    private readonly datePickerOptions = (): AirDatepickerOptions => {
        const today = new Date();
        // Same day next month, clamped to that month's last day (Jan 31 -> Feb 28), matching the API's AddMonths(1).
        const nextMonthIndex = today.getMonth() + 1;
        const daysInNextMonth = new Date(today.getFullYear(), nextMonthIndex + 1, 0).getDate();
        const nextMonth = new Date(today.getFullYear(), nextMonthIndex, Math.min(today.getDate(), daysInNextMonth));
        const initiallySelectedDate = this.selectedDate();
        return {
            locale: new Language(this.document).predefined().datePickerLocale,
            container: this.date()?.nativeElement.closest('dialog') ?? undefined,
            autoClose: true,
            showOtherMonths: false,
            moveToOtherMonthsOnSelect: false,
            startDate: this.startDate(),
            selectedDates: initiallySelectedDate ? [initiallySelectedDate] : undefined,
            selectOtherMonths: false,
            minDate: this.startDate() ? undefined : today,
            maxDate: this.startDate() ? undefined : nextMonth,
            onBeforeSelect: ({ date }) => !!this.startDate() || date.getDay() !== 0,
            // eslint-disable-next-line @typescript-eslint/no-unused-vars, unused-imports/no-unused-vars
            onSelect: ({ date, formattedDate, datepicker }) => {
                this.resolvedControl?.setValue(formattedDate);
            },
            onRenderCell: ({ date, cellType }) => {
                const saturday = 6, sunday = 0;
                if (cellType === 'day' && (date.getDay() === sunday || date.getDay() === saturday) && !this.startDate()) {
                    return {
                        disabled: true
                    };
                }
                return {};
            }
        };
    };
}
