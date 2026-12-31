import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Menu } from './order-types';

/** The only class that knows the order service's addresses. */
@Injectable({ providedIn: 'root' })
export class OrderApi {
  private readonly http = inject(HttpClient);

  getMenu(): Observable<Menu> {
    return this.http.get<Menu>('/api/menu');
  }
}
