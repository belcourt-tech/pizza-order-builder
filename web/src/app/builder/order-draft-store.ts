import { computed, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { catchError, debounceTime, EMPTY, map, of, switchMap } from 'rxjs';
import { DraftLine, DraftOrder, Menu, Price, Tip } from '../api/order-types';
import { OrderApi } from '../api/order-api';
import { Problem, readProblem } from '../api/problem';

/** A line has an id only so that the page can tell two equal pizzas apart. */
export interface EditableLine extends DraftLine {
  id: number;
}

/** An answer from the service, kept with the exact draft it is about. */
interface Quote {
  draft: DraftOrder;
  price?: Price;
  problem?: Problem;
}

const PAUSE_BEFORE_QUOTE_MS = 250;
const NO_ANSWER: Problem = {
  code: 'no_answer',
  detail: "We can't update the total right now. Check your connection.",
};

/** Holds the order being built. It keeps choices and never works out a price. */
@Injectable()
export class OrderDraftStore {
  private readonly api = inject(OrderApi);
  private nextId = 1;

  readonly menu = signal<Menu | null>(null);
  readonly loadError = signal('');
  readonly lines = signal<EditableLine[]>([]);
  readonly tip = signal<Tip>({ kind: 'Percent', value: '' });
  readonly promoCode = signal<string | null>(null);
  readonly promoMessage = signal('');
  readonly promoFailed = signal(false);
  readonly isEmpty = computed(() => this.lines().length === 0);

  /** What the service is asked to price. It becomes a new object on every change. */
  readonly draft = computed<DraftOrder>(() => ({
    lines: this.lines().map(({ sizeCode, quantity, toppingCodes }) => ({
      sizeCode,
      quantity,
      toppingCodes,
    })),
    tip: this.tip(),
    promoCode: this.promoCode(),
  }));

  private readonly quote = signal<Quote | null>(null);
  private readonly quoteAttempt = signal(0);

  /** The last price that arrived. It can be out of date while a newer one is on its way. */
  readonly price = signal<Price | null>(null);
  readonly problem = computed(() => (this.isAnswered() ? this.quote()?.problem : undefined));
  readonly isUpdating = computed(() => !this.isEmpty() && !this.isAnswered());

  /** True only when the total on screen is the price of the order on screen. */
  readonly canSubmit = computed(() => this.isAnswered() && !!this.quote()?.price);
  private readonly isAnswered = computed(() => this.quote()?.draft === this.draft());

  constructor() {
    const request = computed(() => ({ draft: this.draft(), attempt: this.quoteAttempt() }));
    toObservable(request)
      .pipe(
        debounceTime(PAUSE_BEFORE_QUOTE_MS),
        // A newer draft drops the answer to an older one.
        switchMap(({ draft }) => (draft.lines.length === 0 ? EMPTY : this.askForQuote(draft))),
        takeUntilDestroyed(),
      )
      .subscribe((quote) => {
        this.quote.set(quote);
        if (quote.price) this.showPrice(quote.price);
      });
  }

  /** Asks again after a failure, or when the price may have changed. */
  refreshQuote(): void {
    this.quote.set(null);
    this.quoteAttempt.update((attempt) => attempt + 1);
  }

  /**
   * Tries a code before keeping it. A code that is unknown or doesn't qualify is explained, and any code already on
   * the order stays.
   */
  applyPromo(entered: string): void {
    const code = entered.trim();
    if (!code) return;

    this.api.quote({ ...this.draft(), promoCode: code }).subscribe({
      next: ({ promo }) => {
        if (!promo?.isActive) return this.refusePromo(promo?.message ?? '');

        const replaced = this.promoCode();
        this.promoCode.set(promo.code);
        this.showPromoMessage(
          replaced && replaced !== promo.code
            ? `${promo.code} replaced ${replaced}. You can use one code per order.`
            : '',
        );
      },
      error: (error) => this.refusePromo((readProblem(error) ?? NO_ANSWER).detail),
    });
  }

  removePromo(): void {
    this.promoCode.set(null);
    this.showPromoMessage('');
  }

  private refusePromo(reason: string): void {
    const current = this.promoCode();
    this.showPromoMessage(current ? `${reason} ${current} is still on your order.` : reason, true);
  }

  private showPromoMessage(message: string, failed = false): void {
    this.promoMessage.set(message);
    this.promoFailed.set(failed);
  }

  private showPrice(price: Price): void {
    const before = this.price()?.promo;
    const now = price.promo;
    if (now && before?.code === now.code && before.isActive !== now.isActive)
      this.showPromoMessage(now.isActive ? `${now.code} is back on your order.` : '');
    this.price.set(price);
  }

  private askForQuote(draft: DraftOrder) {
    return this.api.quote(draft).pipe(
      map((price): Quote => ({ draft, price })),
      catchError((error) => of<Quote>({ draft, problem: readProblem(error) ?? NO_ANSWER })),
    );
  }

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
