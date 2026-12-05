import { afterNextRender, ChangeDetectionStrategy, Component, DestroyRef, DOCUMENT, inject, Renderer2 } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterOutlet } from '@angular/router';
import { environment } from '@env';
import { Footer } from '@shared/components/footer/footer';
import { Menu } from '@shared/components/navigation/menu/menu';
import { setupGoogleAnalytics } from '@shared/models/google/tag-manager';
import Language from '@shared/models/language';
import { GlobalLoader } from '@shared/services/global-loader';
import { ScreenSize } from '@shared/services/screen-size';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-root',
  imports: [RouterOutlet, Menu, Footer],
  templateUrl: './application.html',
  styleUrl: './application.scss'
})
export class Application {
  private readonly document = inject(DOCUMENT);

  protected readonly loader = inject(GlobalLoader);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly screenSize = inject(ScreenSize);
  private readonly renderer = inject(Renderer2);

  constructor() {
    this.router.events
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(routingEvent => {
        this.loader.intercept(routingEvent.type);
      });

    afterNextRender(() => {
      if (environment.name === 'Production') {
        setupGoogleAnalytics(this.renderer);
      }

      new Language(this.document).setup();
      this.screenSize.startTrackingResizeOf(this.document);
    });
  }
}
