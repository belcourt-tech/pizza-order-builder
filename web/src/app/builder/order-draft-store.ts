import { computed, effect, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, debounceTime, EMPTY, finalize, map, of, switchMap } from 'rxjs';
import { DraftLine, DraftOrder, Menu, Order, Price, Tip } from '../api/order-types';
import { OrderApi } from '../api/order-api';
import { Problem, readProblem } from '../api/problem';
import { DraftStorage, PendingRequest } from './draft-storage';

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
  detail: "We can't reach the restaurant right now. Check your connection.",
};

/** Holds the order being built. It keeps choices and never works out a price. */
@Injectable()
export class OrderDraftStore {
  private readonly api = inject(OrderApi);
  private readonly storage = inject(DraftStorage);
  private readonly router = inject(Router);
  private nextId = 1;

  /** Set when changing a placed order, and null when building a new one. */
  readonly editingId = signal<string | null>(null);
  private readonly isOpen = signal(false);
  private readonly storageName = computed(() =>
    this.editingId() ? `pizza-edit-${this.editingId()}` : 'pizza-draft',
  );

  readonly menu = signal<Menu | null>(null);
  readonly loadError = signal('');
  readonly lines = signal<EditableLine[]>([]);
  readonly tip = signal<Tip>({ kind: 'Percent', value: '' });
  readonly promoCode = signal<string | null>(null);
  /** What is in the promo box and not applied yet. */
  readonly typedPromo = signal('');
  private readonly isTryingPromo = signal(false);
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

  /** Set from the moment the order is sent until the service gives a clear answer. The order is locked meanwhile. */
  readonly pending = signal<PendingRequest | null>(null);
  readonly isSending = signal(false);
  private readonly refusal = signal<{ draft: DraftOrder; reason: string } | null>(null);

  /** Why the last attempt was refused, until the order changes. */
  readonly sendProblem = computed(() =>
    this.refusal()?.draft === this.draft() ? this.refusal()!.reason : '',
  );

  /** The last price that arrived. It can be out of date while a newer one is on its way. */
  readonly price = signal<Price | null>(null);
  readonly problem = computed(() => (this.isAnswered() ? this.quote()?.problem : undefined));
  readonly isUpdating = computed(
    () => !this.isEmpty() && (this.isTryingPromo() || !this.isAnswered()),
  );

  /** True only when the total on screen is the price of the order on screen. */
  readonly canSubmit = computed(
    () => !this.isTryingPromo() && this.isAnswered() && !!this.quote()?.price,
  );
  private readonly isAnswered = computed(() => this.quote()?.draft === this.draft());

  constructor() {
    effect(() => this.isOpen() && this.keep(this.draft(), this.pending()));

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

  /** Sends the order, or sends the same request again when the last attempt got no answer. */
  send(): void {
    const total = this.price()?.totalCents;
    if (this.isSending() || (!this.pending() && !(this.canSubmit() && total !== undefined))) return;

    const typed = this.typedPromo().trim();
    if (typed && !this.pending()) {
      this.showPromoMessage(
        `You typed ${typed} but didn't apply it. Select Apply, or clear the box to order without it.`,
        true,
      );
      return;
    }

    const draft = this.draft();
    const request = this.pending() ?? { key: newKey(), expectedTotalCents: total! };
    this.pending.set(request);
    this.isSending.set(true);
    this.keep(draft, request); // before sending, so a reload can't lose the key

    const editingId = this.editingId();
    const answer = editingId
      ? this.api.saveEdit(editingId, request.key, draft, request.expectedTotalCents)
      : this.api.submit(request.key, draft, request.expectedTotalCents);
    answer.subscribe({
      next: (order) => this.finish(order.id),
      error: (error) => {
        this.isSending.set(false);
        const problem = readProblem(error);
        if (!problem) return; // it may have arrived, so the order stays locked with its key

        if (problem.code === 'order_locked') return this.finish(editingId!, problem.detail);

        this.pending.set(null);
        this.refusal.set({ draft, reason: problem.detail });
        if (problem.code === 'price_changed') this.refreshQuote();
      },
    });
  }

  /** Forgets the draft and shows the placed order. */
  private finish(orderId: string, notice = ''): void {
    this.isOpen.set(false);
    this.storage.remove(this.storageName());
    this.router.navigate(['/orders', orderId], { state: { notice } });
  }

  /** A new order is kept while it has pizzas. An edit is kept only while its result is unknown. */
  private keep(draft: DraftOrder, pending: PendingRequest | null): void {
    const isWorthKeeping = this.editingId() ? !!pending : draft.lines.length > 0;
    if (isWorthKeeping) this.storage.save(this.storageName(), { draft, pending });
    else this.storage.remove(this.storageName());
  }

  private loadOrder(id: string): void {
    this.api.getOrder(id).subscribe({
      next: (order) => {
        if (order.status !== 'NotStarted') return this.finish(id);
        this.fill(draftOf(order));
        this.isOpen.set(true);
      },
      error: (error) => this.loadError.set((readProblem(error) ?? NO_ANSWER).detail),
    });
  }

  private fill(draft: DraftOrder): void {
    this.lines.set(draft.lines.map((line) => ({ ...line, id: this.nextId++ })));
    this.tip.set(draft.tip);
    this.promoCode.set(draft.promoCode);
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
    this.typedPromo.set('');
    if (!code) return;

    this.isTryingPromo.set(true); // the order can't be sent until the code is settled

    this.api
      .quote({ ...this.draft(), promoCode: code })
      .pipe(finalize(() => this.isTryingPromo.set(false)))
      .subscribe({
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

  /** Starts with the kept draft, or with a placed order that the customer wants to change. */
  open(orderId?: string): void {
    this.editingId.set(orderId ?? null);
    this.loadMenu();

    const saved = this.storage.load(this.storageName());
    if (saved && (!orderId || saved.pending)) {
      this.fill(saved.draft);
      this.pending.set(saved.pending);
      this.isOpen.set(true);
    } else if (orderId) {
      this.loadOrder(orderId);
    } else {
      this.isOpen.set(true);
    }
  }

  loadMenu(): void {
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

/** The choices behind a placed order, ready to change. */
function draftOf({ price, tip }: Order): DraftOrder {
  const amount = Number(tip.value);
  return {
    lines: price.lines.map(({ sizeCode, quantity, toppings }) => ({
      sizeCode,
      quantity,
      toppingCodes: toppings.map((topping) => topping.code),
    })),
    tip: {
      kind: tip.kind,
      value: amount ? (tip.kind === 'Percent' ? `${amount}` : tip.value) : '',
    },
    promoCode: price.promo?.code ?? null,
  };
}

/** randomUUID needs HTTPS, and this also has to work on a phone that opens the page by its local network address. */
function newKey(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  return Array.from(bytes, (byte) => byte.toString(16).padStart(2, '0')).join('');
}
