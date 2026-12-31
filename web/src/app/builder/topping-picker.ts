import { Component, input, output } from '@angular/core';
import { CentsPipe } from '../shared/cents.pipe';
import { ToppingCategory } from '../api/order-types';

/** One category of toppings, as buttons that switch on and off. */
@Component({
  selector: 'app-topping-picker',
  imports: [CentsPipe],
  template: `
    <fieldset>
      <legend class="fs-6 fw-semibold">{{ category().name }} toppings</legend>
      <div class="d-flex flex-wrap gap-2">
        @for (topping of category().toppings; track topping.code) {
          @let id = idPrefix() + topping.code;
          <input
            type="checkbox"
            class="btn-check"
            autocomplete="off"
            [id]="id"
            [checked]="selected().includes(topping.code)"
            (change)="toggled.emit(topping.code)"
          />
          <label class="btn btn-outline-success py-2" [for]="id">
            {{ topping.name }}
            <small>+{{ topping.priceCentsBySize[sizeCode()] | cents }}</small>
          </label>
        }
      </div>
    </fieldset>
  `,
})
export class ToppingPicker {
  readonly category = input.required<ToppingCategory>();
  readonly sizeCode = input.required<string>();
  readonly selected = input.required<string[]>();
  readonly idPrefix = input.required<string>();
  readonly toggled = output<string>();
}
