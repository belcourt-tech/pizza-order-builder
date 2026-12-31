import { Pipe, PipeTransform } from '@angular/core';

const dollars = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' });

/** Shows an amount that the service worked out, such as 1428 as $14.28. */
@Pipe({ name: 'cents' })
export class CentsPipe implements PipeTransform {
  transform(cents: number): string {
    return dollars.format(cents / 100);
  }
}
