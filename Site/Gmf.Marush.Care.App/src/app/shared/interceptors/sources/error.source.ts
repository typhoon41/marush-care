import { HttpStatusCode } from '@angular/common/http';

/** Failed API answers and where the error interceptor sends the visitor for each. */
export class ErrorSource {
    static readonly failures = [
        { status: HttpStatusCode.TooManyRequests, outcome: { navigatedTo: 'greška/previše-zahteva', loggedOut: false } },
        { status: HttpStatusCode.InternalServerError, outcome: { navigatedTo: 'greška/sistemska', loggedOut: false } },
        { status: HttpStatusCode.Unauthorized, outcome: { navigatedTo: 'greška/nemate-pristup', loggedOut: true } },
        { status: HttpStatusCode.BadRequest, outcome: { navigatedTo: '', loggedOut: false } }
    ];
}
