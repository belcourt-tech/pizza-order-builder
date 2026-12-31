import { Menu } from './api/order-types';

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
