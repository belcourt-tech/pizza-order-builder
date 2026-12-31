# Screen designs

These mockups were made before the build. The customer screens were built from them with plain Bootstrap styling. The kitchen screen was not built.

- [Order builder](#order-builder)
- [Order status](#order-status)
- [What changed in the build](#what-changed-in-the-build)
- [Kitchen screen (not built)](#kitchen-screen-not-built)

## Order builder

**Mockup, desktop**

<img src="images/mockup-builder-desktop.png" alt="Mockup of the order builder on a desktop, with pizzas on the left and promo, tip and total on the right" width="800">

**Built, desktop**

<img src="images/built-builder-desktop.png" alt="The built order builder on a desktop, with the same layout and a total of $31.23" width="800">

| Mockup, phone | Built, phone |
| --- | --- |
| <img src="images/mockup-builder-phone.png" alt="Mockup of the order builder on a phone, with the total fixed at the bottom" width="300"> | <img src="images/built-builder-phone.png" alt="The built order builder on a phone, with the total fixed at the bottom" width="300"> |

Mockups of three moments on a phone:

| Empty order | SAVE5 is off for now | No reply yet |
| --- | --- | --- |
| <img src="images/mockup-empty-phone.png" alt="Mockup of an empty order with three sizes to pick from" width="250"> | <img src="images/mockup-promo-paused-phone.png" alt="Mockup of a message that SAVE5 is off until the order is over $20.00" width="250"> | <img src="images/mockup-no-reply-phone.png" alt="Mockup of a message that the same order is being sent again" width="250"> |

## Order status

| Mockup, just placed | Mockup, kitchen started before an edit was saved | Built, just placed |
| --- | --- | --- |
| <img src="images/mockup-placed-phone.png" alt="Mockup of a placed order with buttons to change or cancel it" width="250"> | <img src="images/mockup-kitchen-first-phone.png" alt="Mockup of a message that the original order stands" width="250"> | <img src="images/built-status-phone.png" alt="The built status page for an order that is Not Started" width="250"> |

## What changed in the build

- Every pizza stays open for editing. The mockups fold a finished pizza into one line.
- Each topping button shows its own price, instead of one price for the category.
- While a sent order has no reply, it stays visible and locked under a message, instead of moving to a separate screen.
- There is no "Check an order" link. The status page has its own address to save instead.
- The styling is Bootstrap's own.

## Kitchen screen (not built)

The brief doesn't ask for a kitchen screen, so the kitchen moves orders with an [endpoint](../README.md#run-it). This is what a screen could look like. It would first need a list of open orders, which the API doesn't have.

<img src="images/mockup-kitchen-board.png" alt="Mockup of a kitchen board with columns for Not Started, Started and Ready for Pickup" width="800">

If the customer cancels before the kitchen starts, the kitchen is told not to make the order:

<img src="images/mockup-kitchen-cancelled.png" alt="Mockup of the kitchen board with a message that an order was cancelled by the customer" width="800">
