import { Pipe, PipeTransform } from '@angular/core';
import { RoutingDefinition } from '@shared/routes/routes';

@Pipe({
  name: 'translateRoute'
})
export class RouteTranslator implements PipeTransform {
  transform = (key: string) => new RoutingDefinition().translateRoute(key);
}
