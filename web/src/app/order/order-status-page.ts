import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OrderStatus } from '../api/order-types';
import { Receipt } from '../shared/receipt';
import { PlacedOrderStore } from './placed-order-store';

const STEPS: { status: OrderStatus; name: string }[] = [
  { status: 'NotStarted', name: 'Not Started' },
  { status: 'Started', name: 'Started' },
  { status: 'ReadyForPickup', name: 'Ready for Pickup' },
  { status: 'Delivered', name: 'Delivered' },
];

const EXPLANATIONS: Record<OrderStatus, string> = {
  NotStarted:
    'The restaurant has your order. You can change or cancel it until the kitchen starts.',
  Started: "The kitchen is making your order. It can't be changed or cancelled now.",
  ReadyForPickup: 'Your order is ready. You pay when you get it.',
  Delivered: 'Your order was delivered. Enjoy your pizza.',
  Cancelled: "This order was cancelled. The kitchen won't make it, and you owe nothing.",
};

@Component({
  selector: 'app-order-status-page',
  imports: [Receipt, RouterLink],
  providers: [PlacedOrderStore],
  templateUrl: './order-status-page.html',
})
export class OrderStatusPage {
  /** From the address, so the page can be bookmarked. */
  readonly id = input.required<string>();

  protected readonly store = inject(PlacedOrderStore);
  protected readonly steps = STEPS;
  protected readonly explanations = EXPLANATIONS;
  protected readonly isConfirming = signal(false);
  protected readonly currentStep = computed(() =>
    STEPS.findIndex((step) => step.status === this.store.order()?.status),
  );

  constructor() {
    // Set by the builder when the kitchen started the order before an edit was saved.
    this.store.notice.set(history.state?.notice ?? '');

    effect((onCleanup) => {
      const watching = this.store.watch(this.id()).subscribe();
      onCleanup(() => watching.unsubscribe());
    });
  }

  protected cancel(): void {
    this.isConfirming.set(false);
    this.store.cancel(this.id());
  }
}
