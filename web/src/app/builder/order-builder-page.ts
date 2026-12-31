import { Component, inject } from '@angular/core';
import { CentsPipe } from '../api/cents.pipe';
import { LineItemEditor } from './line-item-editor';
import { OrderDraftStore } from './order-draft-store';

@Component({
  selector: 'app-order-builder-page',
  imports: [CentsPipe, LineItemEditor],
  providers: [OrderDraftStore],
  templateUrl: './order-builder-page.html',
})
export class OrderBuilderPage {
  protected readonly store = inject(OrderDraftStore);

  constructor() {
    this.store.load();
  }
}
