import { HttpClient, HttpContext, HttpStatusCode, httpResource } from '@angular/common/http';
import { inject, Service, Signal } from '@angular/core';
import { environment } from '@env';
import { callerHandledStatuses } from '@shared/interceptors/caller-handled-statuses';
import { lastValueFrom } from 'rxjs';
import { DecisionPreview } from './decision-preview';

@Service()
export class AppointmentDecision {
    private static readonly endpoint = `${environment.apiUrl}appointment/decision`;
    // The page explains an invalid, expired or already used link itself.
    private static readonly handled = () =>
        new HttpContext().set(callerHandledStatuses, [HttpStatusCode.BadRequest, HttpStatusCode.NotFound, HttpStatusCode.Conflict]);

    private readonly http = inject(HttpClient);

    readonly preview = (token: Signal<string | undefined>) => httpResource<DecisionPreview>(() => token() ?
        {
            url: AppointmentDecision.endpoint,
            method: 'GET',
            params: { token: token() ?? '' },
            context: AppointmentDecision.handled()
        } : undefined);

    readonly confirm = (token: string) =>
        lastValueFrom(this.http.post<void>(AppointmentDecision.endpoint, { token }, { context: AppointmentDecision.handled() }));
}
