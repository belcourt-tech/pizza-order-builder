-- Prices are whole cents. Rates are basis points, so 650 is 6.5%.

CREATE TABLE IF NOT EXISTS topping_categories (
    code     TEXT PRIMARY KEY,
    name     TEXT NOT NULL,
    rate_bps INTEGER NOT NULL CHECK (rate_bps >= 0)
);

CREATE TABLE IF NOT EXISTS toppings (
    code          TEXT PRIMARY KEY,
    name          TEXT NOT NULL,
    category_code TEXT NOT NULL REFERENCES topping_categories (code)
);

CREATE TABLE IF NOT EXISTS pizza_sizes (
    code        TEXT PRIMARY KEY,
    name        TEXT NOT NULL,
    price_cents INTEGER NOT NULL CHECK (price_cents > 0)
);

-- Each rule kind uses only the settings it needs, so the rest stay null.
CREATE TABLE IF NOT EXISTS promotions (
    code                TEXT PRIMARY KEY COLLATE NOCASE,
    rule_kind           TEXT NOT NULL,
    percent_bps         INTEGER CHECK (percent_bps BETWEEN 0 AND 10000),
    amount_cents        INTEGER CHECK (amount_cents >= 0),
    over_subtotal_cents INTEGER CHECK (over_subtotal_cents >= 0)
);

CREATE TABLE IF NOT EXISTS pricing_settings (
    id           INTEGER PRIMARY KEY CHECK (id = 1),
    tax_rate_bps INTEGER NOT NULL CHECK (tax_rate_bps >= 0)
);
