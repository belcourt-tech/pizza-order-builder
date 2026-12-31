import { inject, Injectable, signal } from '@angular/core';
import { catchError, EMPTY, exhaustMap, finalize, Observable, takeWhile, tap, timer } from 'rxjs';
import { OrderApi } from '../api/order-api';
import { Order } from '../api/order-types';
import { readProblem } from '../api/problem';

const REFRESH_EVERY_MS = 5000;

/** Holds a placed order and keeps its status fresh. */
@Injectable()
export class PlacedOrderStore {
  private readonly api = inject(OrderApi);

  readonly order = signal<Order | null>(null);
  readonly notice = signal('');
  readonly isOffline = signal(false);
  readonly isCancelling = signal(false);

  /** Checks the order again and again until it can no longer change. */
  watch(id: string): Observable<Order> {
    return timer(0, REFRESH_EVERY_MS).pipe(
      exhaustMap(() =>
        this.api.getOrder(id).pipe(catchError((error) => this.waitIfOffline(error))),
      ),
      tap((order) => {
        this.isOffline.set(false);
        this.order.set(order);
      }),
      takeWhile((order) => order.status !== 'Delivered' && order.status !== 'Cancelled'),
      catchError((error) => {
        this.notice.set(readProblem(error)?.detail ?? '');
        return EMPTY;
      }),
    );
  }

  /** Cancels the order, or shows why it can't be. Trying again after a lost answer is safe. */
  cancel(id: string): void {
    this.notice.set('');
    this.isCancelling.set(true);
    this.api
      .cancel(id)
      .pipe(finalize(() => this.isCancelling.set(false)))
      .subscribe({
        next: (order) => this.order.set(order),
        error: (error) => {
          const problem = readProblem(error);
          if (problem?.order) this.order.set(problem.order);
          this.notice.set(
            problem?.detail ?? "We don't know yet if your order was cancelled. Please try again.",
          );
        },
      });
  }

  /** No answer means try again at the next check. A refusal, such as an unknown ID, ends the checks. */
  private waitIfOffline(error: unknown): Observable<never> {
    if (readProblem(error)) throw error;
    this.isOffline.set(true);
    return EMPTY;
  }
}
