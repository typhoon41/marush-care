import { HttpStatusCode } from '@angular/common/http';

/** The decision links the page is opened with, the server's preview answer and what the page then shows. */
export class DecisionPageSource {
    static readonly start = '15.1.2031. 18:15';

    static readonly acceptPreview = { body: { accepted: true, start: DecisionPageSource.start }, status: HttpStatusCode.Ok };

    static readonly links = [
        {
            link: 'an accept link',
            answer: DecisionPageSource.acceptPreview,
            state: {
                message: `Prihvatate zahtev za termin ${DecisionPageSource.start}. Potvrdite odluku.`,
                canConfirm: true,
                confirmLabel: 'Prihvati termin'
            }
        },
        {
            link: 'a reject link',
            answer: { body: { accepted: false, start: DecisionPageSource.start }, status: HttpStatusCode.Ok },
            state: {
                message: `Odbijate zahtev za termin ${DecisionPageSource.start}. Potvrdite odluku.`,
                canConfirm: true,
                confirmLabel: 'Odbij termin'
            }
        },
        {
            link: 'an expired or forged link',
            answer: { body: null, status: HttpStatusCode.NotFound },
            state: { message: 'Link za odluku nije važeći ili je istekao.', canConfirm: false, confirmLabel: 'Odbij termin' }
        }
    ];
}
