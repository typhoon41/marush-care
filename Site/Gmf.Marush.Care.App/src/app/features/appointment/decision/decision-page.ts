import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { isPlatformServer } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, PLATFORM_ID, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { SimplePage } from '@shared/components/page/simple-page';
import { RoutingDefinition } from '@shared/routes/routes';
import { AppointmentDecision } from './appointment-decision';
import { DecisionPreview } from './decision-preview';

/**
 * The owner confirms an emailed accept or reject link here, so opening the link alone decides nothing. The token is the
 * link's fragment, which the browser never sends, so the server renders the page without it.
 */
@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-decision-page',
  imports: [SimplePage],
  templateUrl: './decision-page.html',
  styleUrl: './decision-page.scss'
})
export class DecisionPage {
  private static readonly invalidLink = 'Link za odluku nije važeći ili je istekao.';
  private static readonly alreadyDecided =
    'Odluka nije sačuvana: zahtev je već obrađen ili klijent nije mogao biti obavešten. Pokušajte ponovo.';

  private static readonly question = ({ accepted, start }: DecisionPreview) =>
    `${accepted ? 'Prihvatate' : 'Odbijate'} zahtev za termin ${start}. Potvrdite odluku.`;

  private readonly decisions = inject(AppointmentDecision);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly platform = inject(PLATFORM_ID);
  private readonly routing = new RoutingDefinition();

  private readonly onServer = isPlatformServer(this.platform);
  private readonly fragment = toSignal(this.route.fragment);
  private readonly token = computed(() => this.fragment() ?? undefined);

  private readonly preview = this.decisions.preview(this.token);
  private readonly failure = signal('');
  private readonly refused = signal(false);
  private readonly sending = signal(false);

  protected readonly canConfirm = computed(() => this.preview.hasValue() && !this.refused() && !this.sending());
  protected readonly confirmLabel = computed(() =>
    this.preview.hasValue() && this.preview.value().accepted ? 'Prihvati termin' : 'Odbij termin');

  protected readonly message = computed(() => {
    if (this.failure()) {
      return this.failure();
    }

    if (this.preview.hasValue()) {
      return DecisionPage.question(this.preview.value());
    }

    return this.preview.isLoading() || this.onServer ? 'Učitavanje zahteva...' : DecisionPage.invalidLink;
  });

  protected readonly onConfirm = async() => {
    this.sending.set(true);
    this.failure.set('');
    try {
      await this.decisions.confirm(this.token() ?? '');
      await this.router.navigate([this.routing.translateRoute('client-notified')]);
    } catch(failure) {
      const conflict = failure instanceof HttpErrorResponse && failure.status === HttpStatusCode.Conflict;
      this.refused.set(!conflict);
      this.failure.set(conflict ? DecisionPage.alreadyDecided : DecisionPage.invalidLink);
    } finally {
      this.sending.set(false);
    }
  };
}
