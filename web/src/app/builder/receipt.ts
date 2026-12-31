import { Component, input } from '@angular/core';
import { CentsPipe } from '../api/cents.pipe';
import { Price } from '../api/order-types';

/** Every amount that adds up to the total. */
@Component({
  selector: 'app-receipt',
  imports: [CentsPipe],
  template: `
    <dl class="mb-0">
      @for (line of price().lines; track $index) {
        <div class="d-flex justify-content-between gap-3">
          <dt class="fw-normal">
            {{ line.quantity }} × {{ line.sizeName }}
            <small class="d-block text-body-secondary">
              @for (topping of line.toppings; track topping.code) {
                {{ topping.name }}{{ $last ? '' : ',' }}
              } @empty {
                No toppings
              }
            </small>
          </dt>
          <dd>{{ line.totalCents | cents }}</dd>
        </div>
      }
      <div class="d-flex justify-content-between gap-3 border-top pt-2">
        <dt class="fw-normal">Subtotal</dt>
        <dd>{{ price().subtotalCents | cents }}</dd>
      </div>
      @if (price().discountCents) {
        <div class="d-flex justify-content-between gap-3">
          <dt class="fw-normal">{{ price().promo?.code }} discount</dt>
          <dd>{{ -price().discountCents | cents }}</dd>
        </div>
      }
      <div class="d-flex justify-content-between gap-3">
        <dt class="fw-normal">Tax ({{ price().taxRatePercent }}%)</dt>
        <dd>{{ price().taxCents | cents }}</dd>
      </div>
      <div class="d-flex justify-content-between gap-3">
        <dt class="fw-normal">Tip</dt>
        <dd>{{ price().tipCents | cents }}</dd>
      </div>
      <div class="d-flex justify-content-between gap-3 border-top pt-2 fs-5">
        <dt>Total</dt>
        <dd class="fw-bold mb-0">{{ price().totalCents | cents }}</dd>
      </div>
    </dl>
  `,
})
export class Receipt {
  readonly price = input.required<Price>();
}
