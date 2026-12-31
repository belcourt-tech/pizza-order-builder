import { HttpErrorResponse } from '@angular/common/http';
import { Order } from './order-types';

/** Why the service refused a request. The detail is written for the customer. */
export interface Problem {
  code: string;
  detail: string;
  part?: 'Pizzas' | 'Promo' | 'Tip';
  /** The order as it is now, when the kitchen got to it first. */
  order?: Order;
}

/** Reads the service's reason, or returns null when no clear answer came back. */
export function readProblem(error: unknown): Problem | null {
  const isRefusal = error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500;
  return isRefusal && error.error?.detail ? (error.error as Problem) : null;
}
