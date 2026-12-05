import { afterNextRender, ChangeDetectionStrategy, Component, computed, DOCUMENT, inject, input, signal } from '@angular/core';
import { IComboBoxItem } from '@shared/components/forms/combobox/item';
import { isAction, OptionalKeyboardEvent } from '@shared/functions/keyboard-event';
import Language, { ILanguage } from '@shared/models/language';
import { ComboBox } from '../../forms/combobox/combobox';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-language-selector',
  imports: [ComboBox],
  templateUrl: './selector.html',
  styleUrl: './selector.scss'
})
export class LanguageSelector {
  private readonly document = inject(DOCUMENT);

  readonly horizontal = input<boolean>(false);
  readonly visible = input<boolean>(true);
  // eslint-disable-next-line @typescript-eslint/no-magic-numbers
  protected readonly index = computed(() => this.visible() ? 0 : -1);
  protected readonly language = new Language(this.document);
  protected readonly supportedLanguages: IComboBoxItem[];

  private readonly toItem = (language: ILanguage) => ({
    value: language.value,
    label: language.description
  } as IComboBoxItem);

  protected readonly selectedLanguage = signal(this.toItem(this.language.default));

  constructor() {
    this.supportedLanguages = this.language.supportedLanguages.map(language => this.toItem(language));

    afterNextRender(() => {
      this.selectedLanguage.set(this.toItem(this.language.predefined()));
    });
  }

  protected readonly select = (language: IComboBoxItem, event?: OptionalKeyboardEvent) => {
    if (isAction(event)) {
      const selectedLanguage = this.language.findByValue(language.value);
      this.language.changeTo(selectedLanguage);
    }
  };
}
