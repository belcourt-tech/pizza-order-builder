import { computed, inject, Injectable, signal } from '@angular/core';
import { DraftLine, Menu } from '../api/order-types';
import { OrderApi } from '../api/order-api';

/** A line has an id only so that the page can tell two equal pizzas apart. */
export interface EditableLine extends DraftLine {
  id: number;
}

/** Holds the order being built. It keeps choices and never works out a price. */
@Injectable()
export class OrderDraftStore {
  private readonly api = inject(OrderApi);
  private nextId = 1;

  readonly menu = signal<Menu | null>(null);
  readonly loadError = signal('');
  readonly lines = signal<EditableLine[]>([]);
  readonly isEmpty = computed(() => this.lines().length === 0);

  load(): void {
    this.loadError.set('');
    this.api.getMenu().subscribe({
      next: (menu) => this.menu.set(menu),
      error: () => this.loadError.set("We can't load the menu right now."),
    });
  }

  addLine(sizeCode: string): void {
    const line = { id: this.nextId++, sizeCode, quantity: 1, toppingCodes: [] };
    this.lines.update((lines) => [...lines, line]);
  }

  updateLine(changed: EditableLine): void {
    this.lines.update((lines) => lines.map((line) => (line.id === changed.id ? changed : line)));
  }

  removeLine(id: number): void {
    this.lines.update((lines) => lines.filter((line) => line.id !== id));
  }
}
