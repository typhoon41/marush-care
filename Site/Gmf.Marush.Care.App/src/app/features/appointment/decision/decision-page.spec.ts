import { HttpStatusCode, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { environment } from '@env';
import { of } from 'rxjs';
import { DecisionPage } from './decision-page';
import { DecisionPageSource } from './sources/decision-page.source';

/** The page keeps its template state protected; the specs read it the same way the template does. */
interface DecisionPageState {
    message: Signal<string>;
    canConfirm: Signal<boolean>;
    confirmLabel: Signal<string>;
    onConfirm: () => Promise<void>;
}

const endpoint = `${environment.apiUrl}appointment/decision`;

const open = async(token: string, answer: { body: object | null; status: HttpStatusCode }) => {
    TestBed.configureTestingModule({ providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: ActivatedRoute, useValue: { fragment: of(token) } }
    ] });
    const fixture: ComponentFixture<DecisionPage> = TestBed.createComponent(DecisionPage);
    TestBed.tick();
    TestBed.inject(HttpTestingController)
        .expectOne(request => request.url === `${endpoint}/preview` && request.method === 'POST' && request.body?.token === token)
        .flush(answer.body, { status: answer.status, statusText: 'answer' });
    await fixture.whenStable();
    return fixture.componentInstance as unknown as DecisionPageState;
};

const stateOf = (page: DecisionPageState) => ({
    message: page.message(),
    canConfirm: page.canConfirm(),
    confirmLabel: page.confirmLabel()
});

const confirmAnswered = async(page: DecisionPageState, status: HttpStatusCode) => {
    const confirmation = page.onConfirm();
    TestBed.inject(HttpTestingController).expectOne(request => request.url === endpoint && request.method === 'POST')
        .flush(null, { status, statusText: 'answer' });
    await confirmation;
    return page;
};

describe('DecisionPage', () => {
    it.each(DecisionPageSource.links)('asks to confirm $link', async({ answer, state }) => {
        const page = await open('token', answer);

        expect(stateOf(page)).toEqual(state);
    });

    it('explains a decision the server refused as already made', async() => {
        const page = await open('token', DecisionPageSource.acceptPreview);

        await confirmAnswered(page, HttpStatusCode.Conflict);

        expect(stateOf(page)).toEqual({
            message: 'Odluka nije sačuvana: zahtev je već obrađen ili klijent nije mogao biti obavešten. Pokušajte ponovo.',
            canConfirm: false,
            confirmLabel: 'Prihvati termin'
        });
    });
});
