# Product design

This is the design that was approved before any code was written, updated to match what was built. The [README](../README.md) covers running, testing, the API and the assumptions.

- [Architecture](#architecture)
- [Order lifecycle](#order-lifecycle)
- [Database](#database)
- [Service classes](#service-classes)
- [Front-end classes](#front-end-classes)
- [Design patterns](#design-patterns)

See also the [screen designs](screens.md) and the [decision log](decisions.md).

## Architecture

The order builder and the order service are two processes that talk over HTTP. Only the service knows prices and rules, so a pricing change never depends on a customer's browser picking it up.

```mermaid
flowchart LR
  customer([Customer]) --> pages
  subgraph web["Process 1: Angular order builder"]
    pages["Pages and components<br/>show the order, collect input"]
    store["Draft store<br/>holds the draft, does no money math"]
    gateway["API client<br/>timeouts, retries, order key"]
    pages --> store --> gateway
  end
  subgraph api["Process 2: .NET order service"]
    endpoints["API controllers<br/>check request shape, map errors"]
    app["Application services<br/>quote, order, kitchen"]
    domain["Domain<br/>pricing, promos, tips, status rules"]
    repo["Repositories<br/>transactions, conditional updates"]
    endpoints --> app
    app --> domain
    app --> repo
  end
  gateway -- HTTP + JSON --> endpoints
  kitchen([Kitchen<br/>curl or Swagger]) -- HTTP + JSON --> endpoints
  repo --> db[(SQLite<br/>menu, promos, orders)]
```

## Order lifecycle

Customers can edit or cancel only while an order is Not Started, and the kitchen moves it forward one step at a time. Cancelled is the one status added to the brief's four.

```mermaid
stateDiagram-v2
  state "Not Started" as NS
  state "Ready for Pickup" as Ready
  [*] --> NS: customer submits
  NS --> NS: customer saves an edit
  NS --> Started: kitchen starts
  NS --> Cancelled: customer cancels
  Started --> Ready: kitchen
  Ready --> Delivered: kitchen
  Delivered --> [*]
  Cancelled --> [*]
```

### A retry after a timeout creates one order

The page makes one key per order and reuses it on every retry. The database refuses a second copy of that key, even if two retries arrive together.

```mermaid
sequenceDiagram
  autonumber
  participant A as Angular
  participant S as Order service
  participant D as SQLite
  Note over A: Create key K, save it in the browser
  A->>S: Submit order, key K, expected total
  S->>D: Look up key K
  D-->>S: Not seen before
  S->>S: Price from the database, compare totals
  S->>D: One transaction, insert order and key K
  D-->>S: Saved as order 42
  S--xA: Reply is lost on the network
  Note over A: Timeout, send the same request again
  A->>S: Submit order, key K, same body
  S->>D: Look up key K
  D-->>S: Order 42, same request
  S-->>A: 200 OK, order 42
  Note over A,D: Key K with a different body gets a 409 and creates nothing
```

### A cancel against a kitchen start has one winner

Both actions are a single conditional update. Whichever changes the row first wins. The other changes no rows and gets a clear message.

```mermaid
sequenceDiagram
  autonumber
  participant C as Customer
  participant S as Order service
  participant D as SQLite
  participant K as Kitchen
  par At the same moment
    C->>S: Cancel order 42
  and
    K->>S: Start order 42
  end
  S->>D: Set Cancelled if Not Started
  D-->>S: 1 row changed
  S->>D: Set Started if Not Started
  D-->>S: 0 rows changed
  S-->>C: 200 OK, cancelled
  S-->>K: 409, order was cancelled
  Note over C,K: If the kitchen's update runs first, the customer gets the 409
```

### An edit against a kitchen start follows the same rule

An edit is saved in one transaction, and only if the order is still Not Started at that moment. If the kitchen started first, the original order stands and the customer is told why.

```mermaid
sequenceDiagram
  autonumber
  participant C as Customer
  participant S as Order service
  participant K as Kitchen
  Note over C: Changes the order on screen
  alt Order is still Not Started
    C->>S: Save changes, with a new key
    S->>S: Reprice, recheck promo
    S-->>C: 200 OK, new total
  else Kitchen starts first
    K->>S: Start order 42
    S-->>K: 200 OK, Started
    C->>S: Save changes, with a new key
    S-->>C: 409, the kitchen has started
  end
```

## Database

Menu data and order data are separate groups of tables. Money is stored as whole cents and rates as basis points, so 650 is 6.5%. The scripts are in [`Data/Sql`](../service/src/PizzaOrders.Service/Data/Sql).

### Menu and pricing tables

```mermaid
erDiagram
  topping_categories ||--o{ toppings : "sets the rate for"
  topping_categories {
    text code PK "BASIC, PREMIUM"
    text name
    int rate_bps "800 = 8%, 1100 = 11%"
  }
  toppings {
    text code PK "PEPPERONI"
    text name
    text category_code FK
  }
  pizza_sizes {
    text code PK "SMALL"
    text name
    int price_cents "500, 700, 1200"
  }
  promotions {
    text code PK "SAVE5"
    text rule_kind "enum PromoRuleKind"
    int percent_bps "nullable"
    int amount_cents "nullable"
    int over_subtotal_cents "nullable, strictly over"
  }
  pricing_settings {
    int id PK "one row"
    int tax_rate_bps "650 = 6.5%"
  }
```

SQLite has no enum type, so `PromoRuleKind`, `OrderStatus` and `TipKind` are C# enums stored by name. The names stay readable in the database, and reordering an enum in code can't change what old rows mean.

### Order tables

```mermaid
erDiagram
  promotions |o--o{ orders : "discounts"
  orders ||--|{ order_lines : "contains"
  orders ||--|{ order_requests : "was changed by"
  pizza_sizes ||--o{ order_lines : "sets the base price for"
  order_lines ||--o{ order_line_toppings : "has"
  toppings ||--o{ order_line_toppings : "tops"
  orders {
    text id PK "random GUID"
    text status "enum OrderStatus, CHECK"
    text promo_code FK "kept while inactive"
    text tip_kind "enum TipKind, CHECK"
    int tip_value "cents or bps, 0 or more"
    int subtotal_cents
    int discount_cents
    int tax_rate_bps "copied"
    int tax_cents
    int tip_cents
    int total_cents
    text created_at
    text updated_at
  }
  order_lines {
    int id PK
    text order_id FK
    int position
    text size_code FK
    int quantity "CHECK over 0"
    int base_price_cents "copied"
    int unit_price_cents "copied"
  }
  order_line_toppings {
    int line_id PK, FK
    text topping_code PK, FK
    int price_cents "copied"
  }
  order_requests {
    text request_key PK "stops duplicates"
    text order_id FK
    text kind "Submit or Edit, CHECK"
    text body_hash "tells a retry from a new request"
    text created_at
  }
```

- **Copied prices:** an order keeps the prices and the tax rate it was charged, so a later change can't rewrite an old receipt.
- **Request keys in their own table:** both a submission and an edit can be retried safely, and the keys last as long as the order.
- **One promo column:** it enforces one code per order. Stacking promos would need a table of codes for each order.

## Service classes

Pricing is a pure calculation with no database or HTTP code in it, so it can be tested alone. The classes around it load data, save orders and enforce the lifecycle.

### How a total is calculated

Two large pizzas with pepperoni and bacon, ILOVEPIZZA and a 15% tip. Each charge is rounded half up to the cent, and the total is the sum of the rounded amounts.

```mermaid
flowchart TB
  a["Unit price: 12.00 + 0.96 + 1.32 = 14.28"] --> b["Subtotal: 14.28 x 2 = 28.56"]
  b --> c["Discount 10%: 2.856 rounds to 2.86"]
  c --> d["Discounted subtotal: 25.70"]
  d --> e["Tax 6.5%: 1.6705 rounds to 1.67"]
  d --> f["Tip 15%: 3.855 rounds to 3.86"]
  e --> g["Total: 25.70 + 1.67 + 3.86 = 31.23"]
  f --> g
```

### Pricing and promos

```mermaid
classDiagram
  direction TB
  class PriceCalculator {
    +Calculate(OrderDraft, Menu, IPromoRule) PriceBreakdown
  }
  class Money {
    <<value object>>
    +long Cents
    +PercentHalfUp(BasisPoints) Money
  }
  class PriceBreakdown {
    <<value object>>
    +List~PricedLine~ Lines
    +Money Subtotal
    +PromoOutcome Promo
    +Money Discount
    +BasisPoints TaxRate
    +Money Tax
    +Money Tip
    +Money Total
  }
  class Menu {
    +BasisPoints TaxRate
    +TryGetSize(code, out PizzaSize) bool
    +TryGetTopping(code, out Topping) bool
  }
  class Topping {
    +ToppingCategory Category
    +PriceOn(PizzaSize) Money
  }
  class ITip {
    <<interface>>
    +TipKind Kind
    +long Value
    +AmountOn(Money discountedSubtotal) Money
  }
  class DollarTip
  class PercentTip
  class IPromoRule {
    <<interface>>
    +Evaluate(Money subtotal) PromoOutcome
  }
  class PercentOffRule
  class AmountOffRule
  class NoPromo
  class PromoOutcome {
    <<value object>>
    +string Code
    +bool IsActive
    +Money Discount
    +string Message
  }
  class PromoRuleFactory {
    +Create(Promotion) IPromoRule
  }
  PriceCalculator ..> Menu : reads prices
  PriceCalculator ..> PriceBreakdown : returns
  PriceCalculator ..> ITip : asks for tip
  PriceCalculator ..> IPromoRule : asks for discount
  PromoRuleFactory ..> IPromoRule : builds
  IPromoRule ..> PromoOutcome : returns
  Menu *-- Topping
  PriceBreakdown *-- Money
  ITip <|.. DollarTip
  ITip <|.. PercentTip
  IPromoRule <|.. NoPromo
  IPromoRule <|.. AmountOffRule
  IPromoRule <|.. PercentOffRule
```

`PromoOutcome` says whether the code is active, how much came off and what to tell the customer. An order keeps a code that is inactive, and every quote evaluates it again, so SAVE5 comes back without being typed again.

### Orders and lifecycle

```mermaid
classDiagram
  direction TB
  class MenuController
  class QuotesController
  class OrdersController
  class KitchenController
  class QuoteService {
    +Quote(OrderDraft) PriceBreakdown
  }
  class OrderService {
    +Get(id) Order
    +Submit(key, OrderDraft, expectedTotal) Order
    +SaveEdit(id, key, OrderDraft, expectedTotal) Order
    +Cancel(id) Order
  }
  class KitchenService {
    +MoveTo(id, OrderStatus) Order
  }
  class OrderDescriber {
    +Describe(lines) string
  }
  class OrderStatusRules {
    <<static>>
    +CanMove(from, to) bool
    +TextFor(status) string
  }
  class PriceCalculator
  class PromoRuleFactory
  class IOrderRepository {
    <<interface>>
    +Find(id) Order
    +FindRequest(key) OrderRequest
    +Add(Order, OrderRequest) bool
    +TrySaveEdit(Order, OrderRequest) EditResult
    +TryMove(id, from, to, now) bool
  }
  class IMenuRepository {
    <<interface>>
    +Load() Menu
    +FindPromo(code) Promotion
  }
  class SqliteOrderRepository
  class SqliteMenuRepository
  class Order {
    <<record>>
    +Guid Id
    +OrderStatus Status
    +PriceBreakdown Price
    +ITip Tip
    +DateTimeOffset CreatedAt
    +DateTimeOffset UpdatedAt
  }
  MenuController --> IMenuRepository
  QuotesController --> QuoteService
  OrdersController --> OrderService
  KitchenController --> KitchenService
  QuotesController --> OrderDescriber
  OrdersController --> OrderDescriber
  KitchenController --> OrderDescriber
  OrderService --> QuoteService : reprices with
  OrderService --> IOrderRepository
  KitchenService --> IOrderRepository
  KitchenService ..> OrderStatusRules
  QuoteService --> IMenuRepository
  QuoteService --> PromoRuleFactory
  QuoteService --> PriceCalculator
  IOrderRepository <|.. SqliteOrderRepository
  IMenuRepository <|.. SqliteMenuRepository
  IOrderRepository ..> Order
```

`OrderService` prices through the same `QuoteService` that feeds the running total. It compares the result with the total the customer saw, and refuses the order with the new price if they differ.

## Front-end classes

The front end is one Angular page app for customers. The kitchen uses the plain endpoint, and its [screen](screens.md#kitchen-screen-not-built) was designed but not built.

### One page, three layouts

The same components rearrange with Bootstrap's grid. There is no separate phone version.

```mermaid
flowchart LR
  subgraph phone["Phone, under 768 px"]
    direction TB
    p1["Pizzas<br/>full width"] --- p2["Promo, tip and receipt<br/>full width, below the pizzas"] --- p3["Bar fixed to the bottom<br/>total and Place order"]
  end
  subgraph tablet["Tablet, 768 px and up"]
    direction LR
    t1["Pizzas<br/>7 of 12 columns"] --- t2["Promo, tip, receipt<br/>and Place order<br/>5 of 12 columns"]
  end
  subgraph desktop["Desktop, 992 px and up"]
    direction LR
    d1["Pizzas<br/>8 of 12 columns"] --- d2["Promo, tip, receipt<br/>and Place order<br/>4 of 12 columns,<br/>stays in view"]
  end
  phone ~~~ tablet ~~~ desktop
```

### Components and stores

Pages talk to a store, stores talk to one API client, and the small components only take inputs and emit events. No Angular class contains a price or a rate.

```mermaid
classDiagram
  direction TB
  class OrderBuilderPage {
    <<page>>
  }
  class OrderStatusPage {
    <<page>>
  }
  class LineItemEditor {
    <<component>>
    +input line
    +output lineChanged
    +output removed
  }
  class ToppingPicker {
    <<component>>
    +input category
    +output toggled
  }
  class PromoCodeBox {
    <<component>>
    +input promo
    +output codeEntered
    +output codeRemoved
  }
  class TipSelector {
    <<component>>
    +input tip
    +output tipChanged
  }
  class OrderSummary {
    <<component>>
    +input price
  }
  class SendButton {
    <<component>>
    +input canSubmit
    +output send
  }
  class Receipt {
    <<component>>
    +input price
  }
  class OrderDraftStore {
    <<facade>>
    +Signal draft
    +Signal price
    +Signal canSubmit
    +Signal pending
    +open(orderId) void
    +addLine(sizeCode) void
    +updateLine(line) void
    +removeLine(id) void
    +applyPromo(code) void
    +send() void
  }
  class PlacedOrderStore {
    <<facade>>
    +Signal order
    +Signal notice
    +watch(id) Observable
    +cancel(id) void
  }
  class DraftStorage {
    +load(name) SavedDraft
    +save(name, SavedDraft) void
    +remove(name) void
  }
  class OrderApi {
    +getMenu() Menu
    +quote(draft) Price
    +submit(key, order, total) Order
    +saveEdit(id, key, order, total) Order
    +cancel(id) Order
    +getOrder(id) Order
  }
  class retryInterceptor {
    <<interceptor>>
  }
  OrderBuilderPage *-- LineItemEditor
  OrderBuilderPage *-- PromoCodeBox
  OrderBuilderPage *-- TipSelector
  OrderBuilderPage *-- OrderSummary
  OrderBuilderPage *-- SendButton
  LineItemEditor *-- ToppingPicker
  OrderSummary *-- Receipt
  OrderStatusPage *-- Receipt
  OrderBuilderPage --> OrderDraftStore
  OrderStatusPage --> PlacedOrderStore
  OrderDraftStore --> DraftStorage
  OrderDraftStore --> OrderApi
  PlacedOrderStore --> OrderApi
  OrderApi ..> retryInterceptor : requests pass through
```

### How the running total stays right

```mermaid
flowchart TB
  a["Customer changes anything"] --> b["Draft signal updates"]
  b --> c["Pause 250 ms for more changes"]
  c --> d["Ask the service for a quote"]
  d --> e{"Newer change made?"}
  e -- yes --> f["Ignore this answer"]
  e -- no --> g["Show the quote, allow submit"]
```

The order can be sent only when the price on screen belongs to the order on screen.

### When an order is sent but no reply comes back

The customer can't tell whether the order arrived. It stays locked until the service answers, because a changed order would no longer match its key. `DraftStorage` keeps the order and its key in the browser, so reloading the page doesn't lose them.

```mermaid
stateDiagram-v2
  [*] --> Editing
  Editing --> Sending: Place order
  Sending --> Placed: order ID received
  Sending --> Editing: service refuses, with a message
  Sending --> Unknown: no reply after retries
  Unknown --> Sending: Try again, same key
  Placed --> [*]
```

## Design patterns

| Pattern | Where | What it buys |
| --- | --- | --- |
| Strategy | `IPromoRule`, `ITip` | Each kind of promo or tip is its own class, and the calculator never checks which one it has |
| Factory | `PromoRuleFactory` | The only place that turns a stored promo into its rule |
| Null object | `NoPromo` | An order without a code is priced the same way as one with a code |
| Value object | `Money`, `PriceBreakdown` | Whole cents and one rounding method |
| Repository | `IOrderRepository`, `IMenuRepository` | Keeps SQL out of the business rules |
| State machine, as a table | `OrderStatusRules` | One list of allowed moves |
| Facade | `OrderDraftStore`, `PlacedOrderStore` | Pages call one object instead of several |
| Observer | Angular signals | A change to the order updates the total by itself |

The classic State pattern, with a class for each status, was considered and left out. The database update has to decide who wins a race, so state classes would repeat that rule in a second place.
