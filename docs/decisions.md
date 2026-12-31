# Decision log

I worked through the design with Claude before any code was written. This log separates what I decided from what Claude proposed.

## Decisions I made

| Decision | Why | What Claude had suggested |
| --- | --- | --- |
| Angular, .NET and SQL | My choice of stack | None, it asked me to choose |
| A percentage tip is based on the price before tax | A tip shouldn't be charged on tax | Tip after tax |
| The discount comes off before the tip | Otherwise a 10% tip is a higher share of what the customer really pays | The same order |
| A new promo replaces the old one | One code at a time, with the active one made clear | Reject the second code |
| The customer is told why SAVE5 came off | The message has to say that the order fell below the minimum | The same |
| SAVE5 comes back by itself once the order is over $20 again | The page says when it goes off and when it comes back | The customer enters it again |
| The page doesn't offer choices that aren't valid | The service still checks them | Checks in the service only |
| Each charge is rounded, so the receipt adds up | I first wanted to round once at the end, then chose this after going through the pros, cons and usual practice | It explained both ways |
| Each order stores its tax rate | An old order can be rechecked after the rate changes | Orders didn't record the rate |
| Fixed sets of values are enums | I suggested an enum for the promo rule kind, and order status and tip kind follow it | Text for the promo rule kind |
| The customer page is built and the kitchen screen is not | The brief asks for an order builder but not a kitchen screen, and I wanted the focus on the service | Mockups of both |

## Proposed by Claude, accepted by me

- The service owns all pricing. If a rule changes, the front end may not get the change.
- SAVE5 needs strictly more than $20, which I checked against the brief's wording.
- Half a cent rounds up.
- A request key stops duplicate orders and lasts as long as the order. The same key with a different order is refused.
- Conditional database updates settle races between the customer and the kitchen.
- Menu prices live in the database, and each promo is its own rule.
- SQLite is the database, and the kitchen uses a simple endpoint.

## Considered and left for later

The brief doesn't ask for these, so I kept them out of the build.

- **Holding an order while it is edited.** The kitchen couldn't start it for up to 10 minutes. Today the kitchen can start it, and the edit is then refused.
- **A 20% fee for cancelling late.** The brief allows cancelling only while an order is Not Started.
- **Extra portions of a topping** at $0.50 each.
- **Start and end dates for promos.** The open question is whether a placed order keeps its discount after the code expires.
- **When and how customers pay.** The brief rules out real payments.
