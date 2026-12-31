-- An order copies the prices and tax rate it was charged, so later menu changes never rewrite a receipt.

CREATE TABLE IF NOT EXISTS orders (
    id             TEXT PRIMARY KEY,
    status         TEXT NOT NULL CHECK (status IN ('NotStarted', 'Started', 'ReadyForPickup', 'Delivered', 'Cancelled')),
    promo_code     TEXT REFERENCES promotions (code), -- kept while the promo is inactive
    tip_kind       TEXT NOT NULL CHECK (tip_kind IN ('Dollars', 'Percent')),
    tip_value      INTEGER NOT NULL CHECK (tip_value >= 0), -- cents or basis points
    subtotal_cents INTEGER NOT NULL,
    discount_cents INTEGER NOT NULL CHECK (discount_cents BETWEEN 0 AND subtotal_cents),
    tax_rate_bps   INTEGER NOT NULL,
    tax_cents      INTEGER NOT NULL,
    tip_cents      INTEGER NOT NULL,
    total_cents    INTEGER NOT NULL,
    created_at     TEXT NOT NULL, -- ISO 8601, UTC
    updated_at     TEXT NOT NULL,
    CHECK (total_cents = subtotal_cents - discount_cents + tax_cents + tip_cents)
);

CREATE TABLE IF NOT EXISTS order_lines (
    id               INTEGER PRIMARY KEY,
    order_id         TEXT NOT NULL REFERENCES orders (id) ON DELETE CASCADE,
    position         INTEGER NOT NULL,
    size_code        TEXT NOT NULL REFERENCES pizza_sizes (code),
    quantity         INTEGER NOT NULL CHECK (quantity > 0),
    base_price_cents INTEGER NOT NULL,
    unit_price_cents INTEGER NOT NULL,
    UNIQUE (order_id, position)
);

CREATE TABLE IF NOT EXISTS order_line_toppings (
    line_id      INTEGER NOT NULL REFERENCES order_lines (id) ON DELETE CASCADE,
    topping_code TEXT NOT NULL REFERENCES toppings (code),
    price_cents  INTEGER NOT NULL,
    PRIMARY KEY (line_id, topping_code)
);

-- One row for each accepted submission or edit. The primary key is what stops a retry from being applied twice.
CREATE TABLE IF NOT EXISTS order_requests (
    request_key TEXT PRIMARY KEY,
    order_id    TEXT NOT NULL REFERENCES orders (id) ON DELETE CASCADE,
    kind        TEXT NOT NULL CHECK (kind IN ('Submit', 'Edit')),
    body_hash   TEXT NOT NULL,
    created_at  TEXT NOT NULL
);
