import { ChangeDetectionStrategy, Component, model } from '@angular/core';
import { environment } from '@env';
import { OptionalKeyboardEvent, isAction } from '@shared/functions/keyboard-event';
import supportedTreatments from '@shared/models/services/treatments/supported-treatments';
import { SelectedService } from '@shared/models/services/treatments/types';

@Component({
  changeDetection: ChangeDetectionStrategy.OnPush,
  selector: 'marush-services-type-selector',
  imports: [],
  templateUrl: './type-selector.html',
  styleUrl: './type-selector.scss'
})
export class TypeSelector {
  protected readonly services = supportedTreatments;
  protected readonly servicesImageFor = (imageName: string) => `${environment.staticContentUrl}images/services/${imageName}.jpg`;
  readonly selectedService = model.required<SelectedService>();

  protected readonly selectService = (service: SelectedService, event?: OptionalKeyboardEvent) => {
    if (isAction(event)) {
      this.setSelectedService(service);
    }
  };

  private readonly setSelectedService = (service: SelectedService) => {
    if (this.selectedService() === service) {
      this.selectedService.set('');
    }
    else {
      this.selectedService.set(service);
    }
  };
}
