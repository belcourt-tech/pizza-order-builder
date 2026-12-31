import { Component, inject, input, OnInit } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CentsPipe } from '../shared/cents.pipe';
import { LineItemEditor } from './line-item-editor';
import { OrderDraftStore } from './order-draft-store';
import { OrderSummary } from './order-summary';
import { PromoCodeBox } from './promo-code-box';
import { SendButton } from './send-button';
import { TipSelector } from './tip-selector';

@Component({
  selector: 'app-order-builder-page',
  imports: [
    CentsPipe,
    LineItemEditor,
    OrderSummary,
    PromoCodeBox,
    RouterLink,
    SendButton,
    TipSelector,
  ],
  providers: [OrderDraftStore],
  templateUrl: './order-builder-page.html',
})
export class OrderBuilderPage implements OnInit {
  /** The placed order to change, from the address. Missing for a new order. */
  readonly id = input<string>();
  protected readonly store = inject(OrderDraftStore);

  ngOnInit(): void {
    this.store.open(this.id());
  }
}
