# Pizza order builder

An Angular page for building a pizza order, and a .NET service that prices and stores it. They run as separate processes and talk over HTTP. Orders are kept in SQLite.

- [Run it](#run-it)
- [Test it](#test-it)
- [API](#api)
- [Assumptions](#assumptions)
- [Design](#design)
- [How AI was used](#how-ai-was-used)

## Run it

With Docker:

```sh
docker compose up --build
```

Without Docker, using the .NET 10 SDK and Node 22.22.3 or later, in two terminals:

```sh
dotnet run --project service/src/PizzaOrders.Service
npm ci --prefix web && npm start --prefix web
```

Either way, open the order builder at <http://localhost:4200>. The service is at <http://localhost:5080>, with interactive API pages at <http://localhost:5080/swagger>. The menu and both promos are added to the database on first start.

To play the kitchen, copy the order ID from the page and move the order along:

```sh
curl -X POST http://localhost:5080/api/kitchen/orders/ORDER_ID/status \
  -H 'Content-Type: application/json' -d '{"status":"Started"}'
```

## Test it

With Docker:

```sh
docker compose -f compose.test.yaml run --build --rm service-tests
docker compose -f compose.test.yaml run --build --rm web-tests
```

Without Docker:

```sh
dotnet test service
npm ci --prefix web && npm test --prefix web -- --watch=false
```

I chose tests for the rules where a mistake costs someone money or a pizza:

| What must always hold | Why it matters | Where |
| --- | --- | --- |
| The total is the sum of the amounts on the receipt, and is the total that was quoted | A customer is never charged something they didn't see | `PriceCalculatorTests`, `SubmitTests` |
| Rounding, the $20.00 and $20.01 boundary, and discount before tax and tip | These are the easiest pricing rules to get wrong by a cent | `Pricing/` |
| One request key gives one order, even with 20 copies at once | Customers on weak connections retry | `SubmitTests`, `EditTests` |
| When a cancel or an edit races the kitchen, there is one result that everyone agrees on | Otherwise a cancelled pizza gets made | `RaceTests` |
| A new size, topping, category or promo is only new rows | This is the extensibility the pricing is built for | `MenuRepositoryTests` |
| The page can only submit when its total belongs to the order on screen, and it retries with the same key | The service's guarantees depend on it | `web/src/app/**/*.spec.ts` |

The service tests use a real SQLite file and real HTTP requests, because the guarantees live in the database.

**Not covered:** the page's two screens and its promo box, receipt and **Place order** button have no automated tests, though the logic behind them does. They were tried in a browser instead. Also not covered are page layout and accessibility, behavior under heavy load, a disk that fills up, and more than one copy of the service.

## API

Amounts are whole cents. Errors are `application/problem+json` with a `detail` written for the customer and a `code` for programs.

| Call | What it does | Why it is safe to repeat |
| --- | --- | --- |
| `GET /api/menu` | Sizes and toppings, with every price | Only reads |
| `POST /api/quotes` | Prices a draft, with a written description | Saves nothing |
| `POST /api/orders` | Places an order | The same `Idempotency-Key` returns the same order |
| `GET /api/orders/{id}` | Status, receipt and description | Only reads |
| `PUT /api/orders/{id}` | Replaces an order that is Not Started | The same `Idempotency-Key` returns the saved order |
| `POST /api/orders/{id}/cancel` | Cancels an order that is Not Started | Cancelling again succeeds |
| `POST /api/kitchen/orders/{id}/status` | Moves an order to `Started`, `ReadyForPickup` or `Delivered`, one step at a time | Naming the current status changes nothing |

Get a price:

```sh
curl http://localhost:5080/api/quotes -H 'Content-Type: application/json' -d '{
  "lines": [{ "sizeCode": "LARGE", "quantity": 2, "toppingCodes": ["PEPPERONI", "BACON"] }],
  "tip": { "kind": "Percent", "value": "15" },
  "promoCode": "ILOVEPIZZA"
}'
```

The answer includes `"totalCents": 3123`. Place the order with the total that the customer saw:

```sh
curl http://localhost:5080/api/orders -H 'Content-Type: application/json' -H 'Idempotency-Key: any-unique-text' -d '{
  "order": {
    "lines": [{ "sizeCode": "LARGE", "quantity": 2, "toppingCodes": ["PEPPERONI", "BACON"] }],
    "tip": { "kind": "Percent", "value": "15" },
    "promoCode": "ILOVEPIZZA"
  },
  "expectedTotalCents": 3123
}'
```

Run it twice and the same order ID comes back. A tip can also be `{ "kind": "Dollars", "value": "4.50" }`.

For the rest, put that ID in place of `ORDER_ID`. Check an order:

```sh
curl http://localhost:5080/api/orders/ORDER_ID
```

Edit it, with the whole new order, its new total and a new key. This one drops the bacon:

```sh
curl -X PUT http://localhost:5080/api/orders/ORDER_ID -H 'Content-Type: application/json' -H 'Idempotency-Key: another-unique-text' -d '{
  "order": {
    "lines": [{ "sizeCode": "LARGE", "quantity": 2, "toppingCodes": ["PEPPERONI"] }],
    "tip": { "kind": "Percent", "value": "15" },
    "promoCode": "ILOVEPIZZA"
  },
  "expectedTotalCents": 2835
}'
```

Cancel it:

```sh
curl -X POST http://localhost:5080/api/orders/ORDER_ID/cancel
```

| Status | `code` | Meaning |
| --- | --- | --- |
| 400 | `invalid_order` | `part` says whether it is about the `Pizzas`, `Promo` or `Tip` |
| 400 | `unreadable_request` | Malformed JSON, a wrong type or a missing `Idempotency-Key` |
| 404 | `order_not_found` | No order has that ID |
| 409 | `price_changed` | The total is out of date. The new receipt is in `price` |
| 409 | `order_locked` | The kitchen started first, or the order was cancelled. The current order is in `order` |
| 409 | `key_reused` | The key was used for a different request |
| 409 | `move_refused` | The kitchen can't make that move from the current status |

## Assumptions

**Pricing**

- A topping costs 8% or 11% of the size price, before other toppings.
- Each charge is rounded once, with half a cent rounded up: each topping, the discount, the tax and the tip. The total adds the rounded amounts, so the receipt always adds up.
- The order of calculation is pizzas, discount, tax, tip. Tax applies to the discounted price.
- A percentage tip is based on the discounted price before tax. "Total bill" could also mean after tax, but a tip shouldn't be charged on tax.
- SAVE5 needs strictly more than $20.00 of pizzas. At exactly $20.00 it is off.
- Delivery is free, and nothing is charged beyond pizzas, tax and tip.

**Promos and tips**

- An order holds one code. A new code that qualifies replaces the old one. A code that doesn't qualify is refused with a reason, and the old one stays.
- If an order drops to $20.00 or less, SAVE5 goes off with a message. It comes back by itself when the order qualifies again.
- Promo codes work in any letter case.
- An empty tip box means no tip. The page never suggests or adds one.
- Tips have at most two decimal places, up to 100% or $1,000. The limits are there to catch typing mistakes.

**Orders**

- Each topping can be added once per pizza. A line can have up to 100 pizzas, and an order up to 50 lines.
- Cancelled is a fifth status, because the brief allows cancelling but doesn't name a status for it. It is final.
- An edited order is priced with today's menu. An order that isn't edited keeps the prices and tax rate it was charged.
- The kitchen can start an order while the customer is editing it. The edit is then refused, and the original order stands.
- If the same order is edited in two tabs or on two devices, the last save wins and replaces the earlier one without a warning. A version number on the order would let the service refuse the older edit.
- Customers pay when they get their order, outside this system.
- The random order ID is the only thing protecting an order, and the kitchen endpoint is open, because authentication is out of scope.

## Design

The [full design](docs/design.md) has diagrams of the architecture, order lifecycle, database and classes. There are also [screen designs](docs/screens.md) and a [decision log](docs/decisions.md).

### Money and where pricing runs

All pricing runs in the service. The page sends choices, never prices, and shows what comes back. If the page also did the math, two copies of the rules would have to agree, and a customer with an old copy of the page open would see the wrong total.

The running total and the final charge come from the same `PriceCalculator`. A submission also carries the total that was on screen. If it no longer matches, nothing is saved and the customer sees the new price first.

Amounts are whole cents in a `Money` type and rates are basis points, so there is no floating point. One method does all the rounding. The database also refuses an order whose amounts don't add up to its total.

### Adding to the menu or the promos

A size, topping, category or promo of an existing kind is a new row in the database. The calculator reads prices and rates from the menu and knows no names.

A new kind of promo needs code: a class behind `IPromoRule`, a value in `PromoRuleKind` and a line in `PromoRuleFactory`. The calculator doesn't change. What else it needs depends on the promo:

- **"Weekdays only"** needs a clock, which the rule can take in its constructor.
- **A new setting,** such as a maximum discount, needs a column in `promotions`, and the menu repository has to read it. The tables are created on first start with no migration tool, so an existing database would need that column added by hand.
- **"Free topping on large pizzas"** depends on the pizzas. Today a rule sees only the subtotal, so `Evaluate` would first need to receive the lines.

Promos can't conflict today, because an order has room for one code and a new one replaces the old. Allowing two would need a table of codes for each order, and one place that decides which codes can be combined and in what order they apply. That order matters: on a $30.00 order, 10% off and then $5 off takes $8.00, while $5 off and then 10% off takes $7.50.

### An order's life

```mermaid
stateDiagram-v2
  [*] --> NotStarted: submit
  NotStarted --> NotStarted: edit
  NotStarted --> Cancelled: customer cancels
  NotStarted --> Started: kitchen starts
  Started --> ReadyForPickup
  ReadyForPickup --> Delivered
```

**Retry after a timeout.** The page makes a random key, saves it in the browser and sends it with the order. The service saves the key in the same transaction as the order, and the key is a primary key. If the reply is lost, the page sends the same request again and the service returns the order it already has. Copies that arrive together also give one order. The same key with a different order is refused. If no answer comes after several tries, the order is locked on the page and the customer can only try again, because changing it could create a second one. Reloading the page keeps the key.

*Guaranteed:* one key never creates two orders. *Not guaranteed:* a customer who clears their browser data, or builds the same order again on another device, gets a new key and so a new order.

**Cancel against kitchen start.** Both run one statement that changes the status only if it is still Not Started:

```sql
UPDATE orders SET status = 'Cancelled' WHERE id = @id AND status = 'NotStarted'
```

SQLite allows one writer at a time, so exactly one of them changes a row. The other sees that nothing changed, reads the order again and explains what happened. An edit uses the same condition in the transaction that replaces the lines, so the kitchen never starts half an edit.

*Guaranteed:* a cancelled order is never started, and a started order is never cancelled or edited. *Not guaranteed:* who wins a close race. If the reply to a cancel is lost, the customer finds out by asking again, which is safe.

### What was cut, and what comes next

- **Kitchen screen:** the kitchen uses an endpoint. The next step is a list of open orders, which the API doesn't have yet.
- **Editing pause:** an order could be held while a customer edits it, so the kitchen doesn't start it halfway through.
- **Promo dates:** there are no start or end dates, so a promo runs until its row is removed. Placed orders point to their promo, so ending one properly needs those dates.
- **SQLite:** it keeps setup to one command, but it limits the service to one machine. The same conditional updates work in PostgreSQL or SQL Server, behind the same repository interfaces.
- **Database changes:** tables are created on first start, with no migration tool for changing them later.
- **Status updates:** the page asks every five seconds. Pushing changes would be quicker and lighter.

## How AI was used

I used Claude throughout. We talked through the brief and the pricing rules first, and it then wrote the [design](docs/design.md) with diagrams, which I reviewed, changed and approved before any code was written. Claude wrote the code, the tests and the first draft of this README, and ran the checks.

**Rejected or fixed**

- In manual testing I found that the tip field was showing 15 but it wasn't reflected in the total, so I asked the AI to address it. The 15 was only example text in an empty box. The box now says "No tip" until a tip is typed.
- For the percentage tip, Claude suggested basing it on the total after tax. I rejected that, because a tip shouldn't be charged on tax. It is based on the discounted price before tax.
- While building, an error response sent the order status as a number instead of its name, because the error handler had separate JSON settings from the rest of the service. A test for a late cancel caught it, and both now share one setting.

**Verified personally**

For testing, I ran through different combinations of orders and tried all the buttons and options available. I also verified, by hand in the running app, the scenario where someone submits an order, edits it, then saves the changes. These manual tests passed.

In one of those checks, I placed an order for $25.59: 2 medium pizzas with sausage, bacon and pineapple, and 1 small pizza with pepperoni, sausage and green peppers, using ILOVEPIZZA and a 10% tip. I then added artichoke hearts to both kinds of pizza and sun-dried tomatoes to the small one, and saved. The order page showed the new toppings, the discount and tip still applied, and a new total of $28.35. I checked the math for this order with a calculator.
