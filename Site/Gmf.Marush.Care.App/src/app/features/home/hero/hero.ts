import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';
import { RoutingDefinition } from '@shared/routes/routes';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-home-hero',
  imports: [RouterModule],
  templateUrl: './hero.html',
  styleUrl: './hero.scss'
})
export class HomeHero {
  private readonly router = inject(Router);
  private readonly routing = new RoutingDefinition();

  protected readonly redirectToAppointments = async() => {
    await this.router.navigate([this.routing.translateRoute('appointment')]);
  };
}
