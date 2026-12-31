import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { DraftOrder, Price } from '../api/order-types';
import { orderOf, priceOf, testMenu } from '../testing';
import { DraftStorage } from './draft-storage';
import { OrderDraftStore } from './order-draft-store';

describe('OrderDraftStore', () => {
  let store: OrderDraftStore;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [OrderDraftStore, provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(OrderDraftStore);
    http = TestBed.inject(HttpTestingController);
    store.open();
    http.expectOne('/api/menu').flush(testMenu);
  });

  afterEach(() => vi.useRealTimers());

  /** Lets the pause pass, then returns the quote request that was sent. */
  function nextQuote() {
    TestBed.tick();
    vi.advanceTimersByTime(300);
    return http.expectOne('/api/quotes');
  }

  it('allows submitting only while the total belongs to the order on screen', () => {
    store.addLine('LARGE');
    expect(store.canSubmit()).toBe(false);

    nextQuote().flush(priceOf(1278));
    expect(store.canSubmit()).toBe(true);

    store.addLine('SMALL');
    expect(store.canSubmit()).toBe(false);
    expect(store.isUpdating()).toBe(true);
  });

  it('ignores an old price that would arrive after a newer change', () => {
    store.addLine('LARGE');
    const old = nextQuote();
    store.addLine('SMALL');
    const current = nextQuote();

    expect(old.cancelled).toBe(true);
    current.flush(priceOf(1811));
    expect(store.price()?.totalCents).toBe(1811);
  });

  it("shows the service's reason when an order can't be priced", () => {
    store.addLine('LARGE');
    nextQuote().flush(
      { code: 'invalid_order', detail: 'The quantity must be from 1 to 100.', part: 'Pizzas' },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(store.problem()?.detail).toBe('The quantity must be from 1 to 100.');
    expect(store.canSubmit()).toBe(false);
  });

  it('can ask again after the connection fails', () => {
    store.addLine('LARGE');
    nextQuote().error(new ProgressEvent('error'));
    expect(store.problem()?.code).toBe('no_answer');

    store.refreshQuote();
    nextQuote().flush(priceOf(1278));
    expect(store.canSubmit()).toBe(true);
  });

  describe('promo codes', () => {
    const save5 = (isActive: boolean) => ({
      promo: { code: 'SAVE5', isActive, message: isActive ? null : 'SAVE5 needs more.' },
    });

    /** Applies a code and answers the trial quote, which is sent without a pause. */
    function tryCode(code: string, answer: Partial<Price>) {
      store.applyPromo(code);
      http.expectOne('/api/quotes').flush(priceOf(2000, answer));
    }

    beforeEach(() => {
      store.addLine('LARGE');
      nextQuote().flush(priceOf(1278));
    });

    it('replaces the current code and says so', () => {
      tryCode('save5', save5(true));
      tryCode('ilovepizza', { promo: { code: 'ILOVEPIZZA', isActive: true, message: null } });

      expect(store.promoCode()).toBe('ILOVEPIZZA');
      expect(store.promoMessage()).toContain('ILOVEPIZZA replaced SAVE5');
    });

    it("keeps the current code when a new one doesn't qualify", () => {
      tryCode('ilovepizza', { promo: { code: 'ILOVEPIZZA', isActive: true, message: null } });
      tryCode('save5', save5(false));

      expect(store.promoCode()).toBe('ILOVEPIZZA');
      expect(store.promoMessage()).toBe('SAVE5 needs more. ILOVEPIZZA is still on your order.');
    });

    it('holds the order back while a code is typed but not applied', () => {
      store.typedPromo.set('ilovepizza');
      store.send();

      http.expectNone('/api/orders');
      expect(store.promoMessage()).toContain("You typed ilovepizza but didn't apply it");

      store.typedPromo.set('');
      store.send();
      http.expectOne('/api/orders');
    });

    it('holds the order back until an applied code is settled', () => {
      store.applyPromo('ilovepizza');
      expect(store.canSubmit()).toBe(false);

      http.expectOne('/api/quotes').flush(priceOf(1278, save5(false)));
      expect(store.canSubmit()).toBe(true);
    });

    it('keeps a code that stops qualifying and says when it is back', () => {
      tryCode('save5', save5(true));
      nextQuote().flush(priceOf(2000, save5(true)));

      store.addLine('SMALL');
      nextQuote().flush(priceOf(1000, save5(false)));
      expect(store.draft().promoCode).toBe('SAVE5');

      store.addLine('SMALL');
      nextQuote().flush(priceOf(2000, save5(true)));
      expect(store.promoMessage()).toBe('SAVE5 is back on your order.');
    });
  });

  describe('sending', () => {
    const lost = () => new ProgressEvent('error');

    beforeEach(() => {
      store.addLine('LARGE');
      nextQuote().flush(priceOf(1278));
    });

    it('sends the total that was on screen and opens the placed order', () => {
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      store.send();
      const sent = http.expectOne('/api/orders');
      sent.flush(orderOf());

      expect(sent.request.body.expectedTotalCents).toBe(1278);
      expect(navigate).toHaveBeenCalledWith(['/orders', 'order-1'], { state: { notice: '' } });
      TestBed.tick();
      expect(TestBed.inject(DraftStorage).load('pizza-draft')).toBeNull();
    });

    it('locks the order when no answer comes, and tries again with the same key and body', () => {
      store.send();
      const first = http.expectOne('/api/orders');
      first.error(lost());
      expect(store.pending()).not.toBeNull();

      store.send();
      const second = http.expectOne('/api/orders');
      expect(second.request.headers.get('Idempotency-Key')).toBe(
        first.request.headers.get('Idempotency-Key'),
      );
      expect(second.request.body).toEqual(first.request.body);
    });

    it('keeps the key through a reload', () => {
      store.send();
      const sent = http.expectOne('/api/orders').request;

      const reloaded = TestBed.runInInjectionContext(() => new OrderDraftStore());
      reloaded.open();

      expect(reloaded.pending()?.key).toBe(sent.headers.get('Idempotency-Key'));
      expect(reloaded.draft()).toEqual(sent.body.order as DraftOrder);
    });

    it('unlocks the order and asks for a new price when the total has changed', () => {
      store.send();
      http
        .expectOne('/api/orders')
        .flush(
          { code: 'price_changed', detail: 'The total is now $13.00.' },
          { status: 409, statusText: 'Conflict' },
        );

      expect(store.pending()).toBeNull();
      expect(store.sendProblem()).toBe('The total is now $13.00.');
      nextQuote().flush(priceOf(1300));
      expect(store.canSubmit()).toBe(true);
    });
  });

  describe('changing a placed order', () => {
    const placed = orderOf({
      price: priceOf(1278, {
        promo: { code: 'SAVE5', isActive: false, message: null },
        lines: [
          {
            sizeCode: 'LARGE',
            sizeName: 'Large',
            quantity: 2,
            toppings: [{ code: 'ONIONS', name: 'Onions', priceCents: 96 }],
            unitPriceCents: 1296,
            totalCents: 2592,
          },
        ],
      }),
    });

    beforeEach(() => {
      store.open('order-1');
      http.expectOne('/api/menu').flush(testMenu);
      http.expectOne('/api/orders/order-1').flush(placed);
    });

    it('starts with the choices of the placed order', () => {
      expect(store.draft()).toEqual({
        lines: [{ sizeCode: 'LARGE', quantity: 2, toppingCodes: ['ONIONS'] }],
        tip: { kind: 'Percent', value: '15' },
        promoCode: 'SAVE5',
      });
    });

    it('returns to the original order with the reason when the kitchen started first', () => {
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
      nextQuote().flush(priceOf(1278));

      store.send();
      http
        .expectOne({ method: 'PUT', url: '/api/orders/order-1' })
        .flush(
          { code: 'order_locked', detail: 'Your original order stands.' },
          { status: 409, statusText: 'Conflict' },
        );

      expect(navigate).toHaveBeenCalledWith(['/orders', 'order-1'], {
        state: { notice: 'Your original order stands.' },
      });
    });
  });
});
