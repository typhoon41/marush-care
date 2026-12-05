import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { OptionalKeyboardEvent, isAction } from '@shared/functions/keyboard-event';
import marushDetails from '@shared/models/marush-details';
import { RoutingDefinition } from '@shared/routes/routes';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-footer',
  imports: [RouterModule],
  templateUrl: './footer.html',
  styleUrl: './footer.scss'
})
export class Footer {
  private readonly router = inject(Router);
  private readonly routing = new RoutingDefinition();

  protected readonly marushDetails = marushDetails;

  protected readonly redirectToContact = async(event?: OptionalKeyboardEvent) => {
    if (isAction(event)) {
      await this.router.navigate([this.routing.translateRoute('contact')]);
    }
  };
}
