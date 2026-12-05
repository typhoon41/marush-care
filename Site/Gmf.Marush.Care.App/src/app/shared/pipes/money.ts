import { Service, Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'money'
})
@Service()
export class Money implements PipeTransform {
  transform = (value: number | string) => {
    if (!value) {
      return '';
    }

    return value.toString()
      .replace(/\B(?=(\d{3})+(?!\d))/gu, '.');
  };
}
