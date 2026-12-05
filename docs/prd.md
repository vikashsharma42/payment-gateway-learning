# DineBook - Product Requirements (PRD)

DineBook lets a customer reserve a table at a restaurant location and, for that booking, order food and pay the bill.
Staff seat, serve and close bookings, managers run their restaurant, and administrators run the platform and its security.

This file describes what the app does today, taken from the code and earlier docs.

## Users and what they need

| Role | Needs |
|------|-------|
| Visitor | Open a restaurant by its address, see locations and each location's menu |
| Customer | Register at a restaurant, book a table, pay the deposit, change or cancel, pre-order food, pay, see history |
| Staff | Choose a location; seat, complete or mark no-show; serve or cancel food orders |
| Manager | Everything staff do, plus menu, tables, locations, restaurant details, tax and access fee |
| Administrator | Restaurants, locations, users, payments and refunds, security monitoring |

## Features and rules

### Restaurants and locations
- A restaurant is reached by its slug; it has one or more locations. Each location has its own menu and tables.
- Tax, access fee and opening hours are per restaurant.
- There is no restaurant list: `/` is not found on purpose.

### Table booking
- The customer picks a day, party size and time. The smallest free table that fits is chosen.
- Defaults (`Dining` section): 10 guests maximum, 60 minutes notice, 30 days ahead, 90 minute duration, 30 minute slots, time zone Asia/Kolkata.
- A guest cannot hold two overlapping bookings at the same restaurant.
- Change (party size, special requests) and cancel close 2 hours before the start.

### Deposit and cancellation
- A booking deposit secures the table (default Rs 600, `Dining:BookingAdvance`).
- On cancel, the deposit less the cancellation fee (default Rs 100) is refunded.
- A paid deposit is used as an advance against the booking's food orders.

### Food ordering and payment
- Food can be pre-ordered while the booking is Confirmed or Seated and before it ends.
- An order has at most 30 different items, 1 to 20 units each.
- Payment is through Cashfree. A payment is paid only when Cashfree says PAID and the amount matches.

### Notifications
- Email (Brevo) for booking confirmation, cancellation, payment receipt and refund. Off unless `Email:Enabled` is true.

### Security
- See [security.md](security.md).

## Booking, orders and payment journey

1. Open `/{slug}`, choose a location, and browse the menu.
2. To book, sign in or create an account. Pick a day, a party size and a time, then confirm. You get a booking code. A guest cannot book a time that overlaps their own booking at that restaurant.
3. On `/{slug}/{locationSlug}/Reservations/{code}` (signed in as the customer who owns the booking):
   - Change the party size or special requests. Changes and cancellations close **2 hours before the start time**.
   - Cancel the booking in a confirmation popup, subject to the same 2-hour cutoff. The deposit, less the cancellation fee, is refunded. If the refund has not gone through, the page shows a **Retry refund** button. Opening the page never calls Cashfree.
   - Pre-order food. Each order is placed in one action.
   - Pay the bill for the orders. This opens `/{slug}/{locationSlug}/Checkout/{id}`, which creates a Cashfree session.
4. Cashfree returns to `/Payment/Result`, which confirms the status with Cashfree. A payment is marked paid only when Cashfree says PAID **and** its `order_amount` equals the amount stored for the payment.
5. Cashfree may also call `/Payment/Webhook` (same amount check). Duplicates are safe: only one of the two requests marks the payment paid, so one receipt email is sent.
6. Deposit, food checkout, advance settlement and deposit refunds for one booking run one at a time (a row lock on the booking), so the deposit cannot be created twice or spent while it is being refunded.

Staff at the booking's location seat the guests, mark completion or no-show, and serve or cancel the food orders.


## Known gaps and not built yet

- The booking page is one page (day, guests, time, confirm). A summary card shows the choice as the guest picks a time, but there is no separate review page yet.
- Menus, bookings and tables are per location. Tax and access-fee rates, and the opening hours, are per restaurant. Payments are per food order.
- There is no "copy menu from another location" button yet. A new location starts with an empty menu.
- The app has no change-password page. (The old committed admin password has been changed, as reported by the owner.)
- An admin refund returns the whole payment through Cashfree. It does not change the food order's status, and it does not cancel a booking. A refunded food payment makes its order unpaid again (an order counts as paid while it has a Paid payment).
- Not built: machine-learning anomaly detection, CAPTCHA (left out on request), alert emails for security events, confirmation emails for food orders, and reminder emails before a booking.
- The Content-Security-Policy is enforced. Check checkout (Cashfree) in a browser after any change to scripts or frames.
- Security counts are kept per server. Behind a load balancer, limits apply slightly differently on each server.
- Webhook timestamp window.
- A separate API project (`DineBook.API`) is planned for the future; it does not exist yet.
- Automated tests are not needed for now (owner decision).
