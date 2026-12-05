import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { RoutingDefinition } from '@shared/routes/routes';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-home-services',
  imports: [RouterModule],
  templateUrl: './services.html',
  styleUrl: './services.scss'
})
export class HomeServices {
  private readonly router = inject(Router);
  private readonly routing = new RoutingDefinition();

  protected readonly redirectToServices = async() => {
    await this.router.navigate([this.routing.translateRoute('services')]);
  };
}

