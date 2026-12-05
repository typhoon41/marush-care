import { HttpEvent, HttpHandlerFn, HttpRequest } from '@angular/common/http';
import { DOCUMENT, inject } from '@angular/core';
import { Observable } from 'rxjs';
import Language from '../models/language';

export const language = (request: HttpRequest<unknown>, next: HttpHandlerFn): Observable<HttpEvent<unknown>> => {
    const authReq = request.clone({
        headers: request.headers.set('Accept-Language', new Language(inject(DOCUMENT)).predefined().value)
    });

    return next(authReq);
};
