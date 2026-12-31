import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { retryInterceptor } from './retry.interceptor';

describe('retryInterceptor', () => {
  let http: HttpTestingController;
  const answers: unknown[] = [];
  const failures: unknown[] = [];

  beforeEach(() => {
    vi.useFakeTimers();
    answers.length = failures.length = 0;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([retryInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    TestBed.inject(HttpClient)
      .post('/api/orders', {}, { headers: { 'Idempotency-Key': 'key-1' } })
      .subscribe({
        next: (answer) => answers.push(answer),
        error: (error) => failures.push(error),
      });
  });

  afterEach(() => vi.useRealTimers());

  it('repeats the same request, with the same key, after a timeout', () => {
    http.expectOne('/api/orders');
    vi.advanceTimersByTime(10_000 + 1000);

    const again = http.expectOne((request) => request.url === '/api/orders');
    expect(again.request.headers.get('Idempotency-Key')).toBe('key-1');
    again.flush('placed');
    expect(answers).toEqual(['placed']);
  });

  it('gives up after three retries', () => {
    for (const wait of [1000, 2000, 4000, 0]) {
      http.expectOne('/api/orders').error(new ProgressEvent('error'));
      vi.advanceTimersByTime(wait);
    }

    expect(failures).toHaveLength(1);
  });

  it('does not repeat a request that the service refused', () => {
    http.expectOne('/api/orders').flush({}, { status: 409, statusText: 'Conflict' });
    vi.advanceTimersByTime(10_000);

    http.expectNone('/api/orders');
    expect(failures).toHaveLength(1);
  });
});
