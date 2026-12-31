-- Existing rows are left alone, so a price changed in the database survives a restart.

INSERT OR IGNORE INTO topping_categories (code, name, rate_bps) VALUES
    ('BASIC',   'Basic',   800),
    ('PREMIUM', 'Premium', 1100);

INSERT OR IGNORE INTO toppings (code, name, category_code) VALUES
    ('PEPPERONI',          'Pepperoni',          'BASIC'),
    ('SAUSAGE',            'Sausage',            'BASIC'),
    ('EXTRA_CHEESE',       'Extra cheese',       'BASIC'),
    ('ONIONS',             'Onions',             'BASIC'),
    ('BLACK_OLIVES',       'Black olives',       'BASIC'),
    ('GREEN_PEPPERS',      'Green peppers',      'BASIC'),
    ('BACON',              'Bacon',              'PREMIUM'),
    ('CHICKEN',            'Chicken',            'PREMIUM'),
    ('GARLIC',             'Garlic',             'PREMIUM'),
    ('ARTICHOKE_HEARTS',   'Artichoke hearts',   'PREMIUM'),
    ('SUN_DRIED_TOMATOES', 'Sun-dried tomatoes', 'PREMIUM'),
    ('PINEAPPLE',          'Pineapple',          'PREMIUM');

INSERT OR IGNORE INTO pizza_sizes (code, name, price_cents) VALUES
    ('SMALL',  'Small',  500),
    ('MEDIUM', 'Medium', 700),
    ('LARGE',  'Large',  1200);

INSERT OR IGNORE INTO promotions (code, rule_kind, percent_bps, amount_cents, over_subtotal_cents) VALUES
    ('ILOVEPIZZA', 'PercentOff', 1000, NULL, NULL),
    ('SAVE5',      'AmountOff',  NULL, 500,  2000);

INSERT OR IGNORE INTO pricing_settings (id, tax_rate_bps) VALUES (1, 650);
