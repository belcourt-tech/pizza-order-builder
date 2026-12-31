import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { orderOf } from '../testing';
import { PlacedOrderStore } from './placed-order-store';

describe('PlacedOrderStore', () => {
  let store: PlacedOrderStore;
  let http: HttpTestingController;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [PlacedOrderStore, provideHttpClient(), provideHttpClientTesting()],
    });
    store = TestBed.inject(PlacedOrderStore);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => vi.useRealTimers());

  function nextCheck() {
    vi.advanceTimersByTime(5000);
    return http.expectOne('/api/orders/order-1');
  }

  it('shows the real status and the reason when a cancel comes too late', () => {
    store.cancel('order-1');
    http.expectOne('/api/orders/order-1/cancel').flush(
      {
        code: 'order_locked',
        detail: 'The kitchen has started this order.',
        order: orderOf({ status: 'Started' }),
      },
      { status: 409, statusText: 'Conflict' },
    );

    expect(store.order()?.status).toBe('Started');
    expect(store.notice()).toBe('The kitchen has started this order.');
  });

  it('keeps checking through a lost connection and stops once delivered', () => {
    store.watch('order-1').subscribe();

    nextCheck().flush(orderOf());
    nextCheck().error(new ProgressEvent('error'));
    expect(store.isOffline()).toBe(true);
    expect(store.order()?.status).toBe('NotStarted');

    nextCheck().flush(orderOf({ status: 'Delivered' }));
    expect(store.isOffline()).toBe(false);

    vi.advanceTimersByTime(20000);
    http.expectNone('/api/orders/order-1');
  });
});
