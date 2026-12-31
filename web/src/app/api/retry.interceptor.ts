import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { retry, throwError, timeout, timer } from 'rxjs';

const ANSWER_WITHIN_MS = 10_000;
const RETRIES = 3;

/**
 * Sends a request again when no clear answer came back, waiting 1, 2 and then 4 seconds. Every call to the service is
 * safe to repeat: submissions and edits carry a request key, and the rest change nothing the second time.
 */
export const retryInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    timeout(ANSWER_WITHIN_MS),
    retry({
      count: RETRIES,
      delay: (error, attempt) =>
        isRefusal(error) ? throwError(() => error) : timer(1000 * 2 ** (attempt - 1)),
    }),
  );

/** A 4xx answer is final. A timeout, a lost connection or a 5xx answer leaves the result unknown. */
function isRefusal(error: unknown): boolean {
  return error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500;
}
