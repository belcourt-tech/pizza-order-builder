import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { DraftOrder, Menu, Order, Price } from './order-types';

/** The only class that knows the order service's addresses. */
@Injectable({ providedIn: 'root' })
export class OrderApi {
  private readonly http = inject(HttpClient);

  getMenu(): Observable<Menu> {
    return this.http.get<Menu>('/api/menu');
  }

  /** Prices a draft without saving it. */
  quote(draft: DraftOrder): Observable<Price> {
    return this.http.post<Price>('/api/quotes', draft);
  }

  getOrder(id: string): Observable<Order> {
    return this.http.get<Order>(`/api/orders/${encodeURIComponent(id)}`);
  }
}
