import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { priceOf } from '../testing';
import { OrderDraftStore } from './order-draft-store';

describe('OrderDraftStore', () => {
  let store: OrderDraftStore;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [OrderDraftStore, provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(OrderDraftStore);
    http = TestBed.inject(HttpTestingController);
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
});
