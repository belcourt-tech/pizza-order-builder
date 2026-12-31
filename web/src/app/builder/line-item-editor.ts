import { Component, computed, input, output } from '@angular/core';
import { CentsPipe } from '../shared/cents.pipe';
import { Menu } from '../api/order-types';
import { EditableLine } from './order-draft-store';
import { ToppingPicker } from './topping-picker';

/** One pizza on the order: its size, toppings and quantity. */
@Component({
  selector: 'app-line-item-editor',
  imports: [CentsPipe, ToppingPicker],
  templateUrl: './line-item-editor.html',
})
export class LineItemEditor {
  readonly line = input.required<EditableLine>();
  readonly menu = input.required<Menu>();
  readonly position = input.required<number>();
  readonly lineChanged = output<EditableLine>();
  readonly removed = output<void>();

  protected readonly idPrefix = computed(() => `line-${this.line().id}-`);

  protected setSize(sizeCode: string): void {
    this.lineChanged.emit({ ...this.line(), sizeCode });
  }

  protected toggleTopping(code: string): void {
    const chosen = this.line().toppingCodes;
    const toppingCodes = chosen.includes(code)
      ? chosen.filter((other) => other !== code)
      : [...chosen, code];
    this.lineChanged.emit({ ...this.line(), toppingCodes });
  }

  /** The service decides which quantities are allowed and explains the limit. */
  protected setQuantity(value: string | number): void {
    this.lineChanged.emit({ ...this.line(), quantity: Math.trunc(Number(value)) || 0 });
  }
}
