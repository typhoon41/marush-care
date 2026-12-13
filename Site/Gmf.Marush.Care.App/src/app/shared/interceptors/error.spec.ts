import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Authentication } from '@shared/services/authentication';
import { firstValueFrom } from 'rxjs';
import { error } from './error';
import { ErrorSource } from './sources/error.source';

const endpoint = 'https://api.marush.test/anything';

/** Sends one request through the interceptor, answers it with the status and reports where the visitor was sent. */
const answerWith = async(status: number) => {
    TestBed.configureTestingModule({
        providers: [provideRouter([]), provideHttpClient(withInterceptors([error])), provideHttpClientTesting()]
    });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const logout = vi.spyOn(TestBed.inject(Authentication), 'logout').mockImplementation(() => undefined);

    /** The interceptor hands some failures back as a value and rethrows others; either way the request is over. */
    const request = Promise.allSettled([firstValueFrom(TestBed.inject(HttpClient).get(endpoint))]);
    const answer = TestBed.inject(HttpTestingController).expectOne(endpoint);
    answer.flush(null, { status, statusText: 'answer' });
    await request;
    return { navigatedTo: navigate.mock.calls[0]?.[0]?.[0] ?? '', loggedOut: logout.mock.calls.length > 0 };
};

describe('error interceptor', () => {
    it.each(ErrorSource.failures)('handles $status', async({ status, outcome }) => {
        const handled = await answerWith(status);

        expect(handled).toEqual(outcome);
    });
});
