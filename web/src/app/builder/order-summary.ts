import { Component, input } from '@angular/core';
import { Price } from '../api/order-types';
import { Receipt } from './receipt';

/** The running total, faded while a newer price is on its way. */
@Component({
  selector: 'app-order-summary',
  imports: [Receipt],
  template: `
    <div class="d-flex justify-content-between align-items-baseline">
      <h2 class="h5">Your total</h2>
      <span class="text-body-secondary small" role="status">{{
        isUpdating() ? 'Updating' : ''
      }}</span>
    </div>
    @if (price(); as price) {
      <app-receipt [class.opacity-50]="isUpdating()" [price]="price" />
    }
  `,
})
export class OrderSummary {
  readonly price = input.required<Price | null>();
  readonly isUpdating = input.required<boolean>();
}
