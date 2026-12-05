import { DOCUMENT, inject, Service } from '@angular/core';

@Service()
export class CookieStorage {
    private readonly document = inject(DOCUMENT);

    readonly save = (key: string, value: string) => {
        const date = new Date();
        // eslint-disable-next-line @typescript-eslint/no-magic-numbers
        const oneYear = 365 * 24 * 60 * 60 * 1000;
        date.setTime(date.getTime() + oneYear);
        const inOneYear = date.toUTCString();
        const domain = window.location.hostname;

        this.document.cookie = `${key}=${value}; expires=${inOneYear}; SameSite=Strict; Secure; path=/; Domain=.${domain}`;
    };

    readonly load = (key: string) => {
        const cookieValue = this.document.cookie.match(`(^|;)\\s*${key}\\s*=\\s*([^;]+)`);
        return cookieValue ? cookieValue.pop() : undefined;
    };
}
