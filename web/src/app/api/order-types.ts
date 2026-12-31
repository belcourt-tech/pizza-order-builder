// The shapes that the order service sends and accepts. Amounts are whole cents.

export interface Menu {
  sizes: Size[];
  categories: ToppingCategory[];
}

export interface Size {
  code: string;
  name: string;
  priceCents: number;
}

export interface ToppingCategory {
  code: string;
  name: string;
  toppings: Topping[];
}

export interface Topping {
  code: string;
  name: string;
  priceCentsBySize: Record<string, number>;
}

export interface DraftLine {
  sizeCode: string;
  quantity: number;
  toppingCodes: string[];
}

export type TipKind = 'Percent' | 'Dollars';

/** The value is the text that the customer typed, such as "15" or "4.50". */
export interface Tip {
  kind: TipKind;
  value: string;
}

export interface DraftOrder {
  lines: DraftLine[];
  tip: Tip;
  promoCode: string | null;
}

export interface Price {
  lines: PricedLine[];
  subtotalCents: number;
  promo: Promo | null;
  discountCents: number;
  taxRatePercent: number;
  taxCents: number;
  tipCents: number;
  totalCents: number;
  description: string;
}

export interface PricedLine {
  sizeCode: string;
  sizeName: string;
  quantity: number;
  toppings: { code: string; name: string; priceCents: number }[];
  unitPriceCents: number;
  totalCents: number;
}

/** An inactive promo stays on the order. Its message says what the order needs. */
export interface Promo {
  code: string;
  isActive: boolean;
  message: string | null;
}

export type OrderStatus = 'NotStarted' | 'Started' | 'ReadyForPickup' | 'Delivered' | 'Cancelled';

export interface Order {
  id: string;
  status: OrderStatus;
  statusText: string;
  price: Price;
  tip: Tip;
}
