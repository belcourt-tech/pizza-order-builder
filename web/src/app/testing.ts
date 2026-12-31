import { Menu, Order, Price } from './api/order-types';

/** A short menu for component tests. */
export const testMenu: Menu = {
  sizes: [
    { code: 'SMALL', name: 'Small', priceCents: 500 },
    { code: 'LARGE', name: 'Large', priceCents: 1200 },
  ],
  categories: [
    {
      code: 'BASIC',
      name: 'Basic',
      toppings: [
        { code: 'ONIONS', name: 'Onions', priceCentsBySize: { SMALL: 40, LARGE: 96 } },
        { code: 'SAUSAGE', name: 'Sausage', priceCentsBySize: { SMALL: 40, LARGE: 96 } },
      ],
    },
  ],
};

/** A price with a total and nothing else worth checking. */
export function priceOf(totalCents: number, changes: Partial<Price> = {}): Price {
  return {
    lines: [],
    subtotalCents: totalCents,
    promo: null,
    discountCents: 0,
    taxRatePercent: 6.5,
    taxCents: 0,
    tipCents: 0,
    totalCents,
    description: '',
    ...changes,
  };
}

export function orderOf(changes: Partial<Order> = {}): Order {
  return {
    id: 'order-1',
    status: 'NotStarted',
    statusText: 'Not Started',
    price: priceOf(1278),
    tip: { kind: 'Percent', value: '15.00' },
    ...changes,
  };
}
