import { Component, inject } from '@angular/core';
import { CentsPipe } from '../api/cents.pipe';
import { LineItemEditor } from './line-item-editor';
import { OrderDraftStore } from './order-draft-store';
import { OrderSummary } from './order-summary';

@Component({
  selector: 'app-order-builder-page',
  imports: [CentsPipe, LineItemEditor, OrderSummary],
  providers: [OrderDraftStore],
  templateUrl: './order-builder-page.html',
})
export class OrderBuilderPage {
  protected readonly store = inject(OrderDraftStore);

  constructor() {
    this.store.load();
  }
}
