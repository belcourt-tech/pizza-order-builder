import { Routes } from '@angular/router';
import { OrderBuilderPage } from './builder/order-builder-page';
import { OrderStatusPage } from './order/order-status-page';

export const routes: Routes = [
  { path: '', component: OrderBuilderPage },
  { path: 'orders/:id', component: OrderStatusPage },
  { path: 'orders/:id/edit', component: OrderBuilderPage },
  { path: '**', redirectTo: '' },
];
