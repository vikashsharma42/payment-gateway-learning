# Booking page (“Your booking”) — UI notes

Covers the customer booking page: `DineBook.Web.Admin/Pages/Reservations/Details.cshtml`,
styled by `DineBook.Web.Admin/wwwroot/css/booking-detail.css`. Read this before changing the page.

## Layout (top to bottom)

1. **Header**: “← My dining” link, restaurant name, “Your booking” title, status badge.
2. **Next step** card (`.next-step`): one message and one button.
   - Deposit due → “Pay your deposit” (+ “Cancel this unpaid booking”).
   - Waiting for restaurant → info only.
   - Confirmed → “Your table is booked”.
3. **Refund alert** (only when a refund is due): “Retry refund”.
4. **Summary row** (`.booking-top`):
   - Left, `.booking-ticket`: date, time, guests, table, name, booking code.
   - Right, `.booking-manage` (only when confirmed and still changeable): change guests/note in a `<details>`, and a cancel button that opens a modal.
   - If confirmed but changes are closed: `.booking-manage-closed` note.
   - On desktop both cards stretch to the same height. `.is-single` removes the right column.
5. **Your food order** (`.booking-orders`): unpaid orders with a “Pay this order” button each.
6. **Pre-order** (`.menu-order` form, shown only when food can be ordered):
   - Sticky category chips (`.menu-chips`), then sections (`.menu-section`) with cards (`.menu-card`).
   - Cart (`#cart`): on desktop it sticks under the navbar. Only the item list scrolls; totals and “Place order” stay visible.
   - On phones: the cart sits under the menu, and a fixed bottom bar (`.cart-mobile-bar`) shows count, total and “View cart”.

## Rules when changing this page

- **Don't reuse these class names.** the old `site.css` (deleted 2026-12-28) defined different components with them:
  - `.booking-hero` (venue hero with dark photo background). This is why the next-step card is `.next-step`.
  - `.preorder-head` (top border and margin). This is why the pre-order header is `.preorder-intro`.
  - `.booking-kicker` and `.booking-title` were also global in the deleted `site.css`. They are used here on purpose.
  - Check with `grep -n "\.your-class" wwwroot/css/*.css` before adding a class.
- **Keep the scripts’ hooks.** the cart and category chip scripts (now inline in `Reservations/Details.cshtml` and `Restaurants/Menu.cshtml`) find elements by `data-*` attributes and class names. Do not rename or remove:
  - Form and cart: `data-menu-order`, `data-item`, `data-id`, `data-name`, `data-price`, `data-add`, `data-stepper`, `data-dec`, `data-inc`, `data-qty`, `data-qty-input`, `data-place-order`, `data-cart-count`, `data-cart-list`, `data-cart-empty`, `data-subtotal`, `data-tax`, `data-fee`, `data-total`, `data-minimum-status`, `data-cart-hint`, `data-mobile-bar`, `data-mobile-count`, `data-mobile-total`, `data-mobile-link`, `data-section`.
  - Attributes on `#cart`: `data-max-qty`, `data-tax-percent`, `data-access-fee`, `data-minimum-food-order`, `data-default-image`.
  - Chips: `.menu-chip`, `.menu-chip-list`, `.menu-chips`, `.menu-section`, and the `#menu-section-{n}` ids.
  - Cart rows are created by the cart script (inline in `Reservations/Details.cshtml`), which uses `.cart-item`, `.cart-thumb`, `.cart-item-info`, `.cart-item-name`, `.cart-item-unit`, `.cart-item-controls`, `.cart-item-line`, `.cart-remove`. Their grid areas are in the stylesheet, so keep those names.
- **Form fields keep their names**: `Code`, `qty_{menuItemId}`, `Change.Guests`, `Change.SpecialRequests`, and the hidden honeypot `website_url`.
- **Page handlers are unchanged**: `Update`, `Cancel`, `RetryRefund`, `Order`, `PayDeposit`. Changing their names needs a matching change in the code-behind.
- **Styles are scoped.** New rules go under `.booking-page` or `.menu-order`. The top of `booking-detail.css` (`.flow-panel`, `.pay-amount`, `.fact-grid`, …) is shared with `Payments/Result.cshtml`. Don't remove it.
- **Money and quantities** come from the server. The cart only shows estimates. Don't move price logic into the client.
- **Accessibility**: keep `aria-live` on counts and totals, `aria-label` on the +/− buttons, and the `:focus-visible` outline.
- **Motion**: respect `prefers-reduced-motion` (already handled for `.booking-page *`).

## Verifying a change

1. Build and run the site (`dotnet run` from `DineBook.Web.Admin`). Open a confirmed booking as the owner, and check each state: deposit due, awaiting restaurant, confirmed, changes closed, and food ordering open.
2. Browser checks at three widths (390, 768, 1280 px):
   - No page-level horizontal scroll (`document.documentElement.scrollWidth <= innerWidth`).
   - Cart rows: the stepper and the line total don't overlap.
   - Desktop: “Place order” stays inside the viewport when the page is scrolled through the pre-order section.
   - Phone: the “View cart” bar appears after adding a dish.
   - Console has no errors.
3. Add 1 and 16+ dishes to the cart to test the scroll and the minimum-order message.

## Open items

- The page was checked in Chromium with sample markup, not against the live ASP.NET server, so run step 1 above before release.
- Dish photos fall back to `img/dishes/default.webp`. Dish names are not translated.
