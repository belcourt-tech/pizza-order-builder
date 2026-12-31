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
