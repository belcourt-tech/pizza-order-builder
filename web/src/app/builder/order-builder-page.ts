import { Component, inject } from '@angular/core';
import { CentsPipe } from '../shared/cents.pipe';
import { LineItemEditor } from './line-item-editor';
import { OrderDraftStore } from './order-draft-store';
import { OrderSummary } from './order-summary';
import { PromoCodeBox } from './promo-code-box';
import { SendButton } from './send-button';
import { TipSelector } from './tip-selector';

@Component({
  selector: 'app-order-builder-page',
  imports: [CentsPipe, LineItemEditor, OrderSummary, PromoCodeBox, SendButton, TipSelector],
  providers: [OrderDraftStore],
  templateUrl: './order-builder-page.html',
})
export class OrderBuilderPage {
  protected readonly store = inject(OrderDraftStore);

  constructor() {
    this.store.load();
  }
}
