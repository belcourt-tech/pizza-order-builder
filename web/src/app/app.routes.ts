import { Routes } from '@angular/router';
import { OrderBuilderPage } from './builder/order-builder-page';

export const routes: Routes = [
  { path: '', component: OrderBuilderPage },
  { path: '**', redirectTo: '' },
];
