import { environment } from '@env';
import { AirDatepickerLocale } from 'air-datepicker';
import localeEnRaw from 'air-datepicker/locale/en';
import localeRuRaw from 'air-datepicker/locale/ru';
import localeSr from './air-datepicker-serbian';
import { CookieStorage } from './cookie-storage';

export type SupportedLanguage = 'sr' | 'en' | 'ru';

export interface ILanguage {
    description: 'SRB' | 'ENG' | 'RUS';
    value: SupportedLanguage;
    iso: 'sr_Latn_RS' | 'en_GB' | 'ru_RU';
    datePickerLocale: AirDatepickerLocale;
}

export default class Language {
    private readonly initial = 'sr';
    private readonly languageKey = 'language';
    private readonly storage = new CookieStorage(this.document);

    constructor(private readonly document: Document) { }

    private readonly unwrap = (translationLocale: { default: AirDatepickerLocale }): AirDatepickerLocale =>
        translationLocale?.default ?? translationLocale;

    private readonly localeEn: AirDatepickerLocale = this.unwrap(localeEnRaw as unknown as { default: AirDatepickerLocale });
    private readonly localeRu: AirDatepickerLocale = this.unwrap(localeRuRaw as unknown as { default: AirDatepickerLocale });

    readonly supportedLanguages: ILanguage[] = [{ description: 'SRB', value: 'sr', datePickerLocale: localeSr, iso: 'sr_Latn_RS' },
    { description: 'ENG', value: 'en', datePickerLocale: this.localeEn, iso: 'en_GB' },
    { description: 'RUS', value: 'ru', datePickerLocale: this.localeRu, iso: 'ru_RU' }];

    readonly setup = () => {
        let urlLanguage = this.urlLanguage();
        if (this.supportedLanguages.every(language => language.value !== urlLanguage)) {
            urlLanguage = this.default.value;
        }

        if (this.storedLanguage() !== urlLanguage) {
            this.save(urlLanguage);
        }
    };

    readonly findByValue = (value: string) => this.supportedLanguages.filter(language =>
        language.value === value)[0] ?? this.default;

    readonly changeTo = (language: ILanguage) => {
        this.save(language.value);
        location.replace(`${environment.url}/${language.value}/`);
    };

    readonly default = this.supportedLanguages.filter(language =>
        language.value === this.initial)[0];

    readonly predefined = () => this.supportedLanguages.filter(language =>
        language.value === (this.storedLanguage() ?? this.default.value))[0] ?? this.default;

    private readonly storedLanguage = () => this.storage.load(this.languageKey);
    private readonly urlLanguage = () => window.location.pathname.split('/')[1] ?? this.default.value;
    private readonly save = (language: string) => this.storage.save(this.languageKey, language);
}
