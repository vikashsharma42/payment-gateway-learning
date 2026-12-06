# DineBook - Product Requirements (PRD)

DineBook lets a customer reserve a table at a restaurant location and, for that booking, order food and pay the bill.
Staff seat, serve and close bookings, managers run their restaurant, and administrators run the platform and its security.

This file describes what the app does today, checked against the code (audit of 2026-12-05). Where something is partial, broken or only planned it is marked as such; see "Status" below.

## Users and what they need

| Role          | Needs                                                                                                       |
| ------------- | ----------------------------------------------------------------------------------------------------------- |
| Visitor       | Open a restaurant by its address, see locations and each location's menu                                    |
| Customer      | Register at a restaurant, book a table, pay the deposit, change or cancel, pre-order food, pay, see history |
| Staff         | Choose a location; seat, complete or mark no-show; serve or cancel food orders                              |
| Manager       | Everything staff do, plus menu, tables, locations, restaurant details, tax and access fee                   |
| Administrator | Restaurants, locations, users, payments and refunds, security monitoring                                    |

## Features and rules

### Restaurants and locations

- A restaurant is reached by its slug; it has one or more locations. Each location has its own menu and tables.
- Tax, access fee and opening hours are per restaurant.
- There is no restaurant list. `/` is the platform entry point, not a restaurant: it sends a signed-in administrator to the admin dashboard and everyone else without a session to `/Admin/Login` (a signed-in customer is sent to their own restaurant). `/{slug}` redirects to the restaurant's default location. An unknown restaurant and an unknown location of a known restaurant each get their own 404 page.

### Table booking

- The customer picks a day, a reservation type (Standard, Large party or Family party), the number of guests within that type's range, and a time. The smallest free table that fits is chosen.
- Parties above the location's online limit are requests: their tables are held, and the restaurant's manager confirms or declines them. A family party prefers a private dining room, then combined tables. No deposit is taken for these requests.
- Party sizes are set per location by its manager (Tables page, booking settings): the online limit, the family party minimum and the largest party. Two locations can use different numbers. `Dining` section defaults (not party sizes): 60 minutes notice, 30 days ahead, 90 minute duration, 30 minute slots, time zone Asia/Kolkata.
- A guest cannot hold two overlapping bookings at the same restaurant.
- Change (party size, special requests) and cancel close 2 hours before the start.

### Deposit and cancellation

- A booking deposit secures the table. Each location sets its own deposit (default Rs 600) and cancellation charge (default Rs 100) in its booking settings. A food order must cost more than the deposit.
- On cancel, the deposit less the cancellation fee (default Rs 100) is refunded.
- A paid deposit is used as an advance against the booking's food orders.

### Food ordering and payment

- Food can be pre-ordered while the booking is Confirmed or Seated and before it ends.
- An order has at most 30 different items, 1 to 20 units each. A Placed order can be served or cancelled by staff; a paid order cannot be cancelled.
- Payment is through Cashfree. A payment is paid only when Cashfree says PAID and the amount matches.

### Notifications

- Email (Brevo) for booking confirmation, cancellation, payment receipt and refund (four templates in `DineBook.Email/Views/Emails`). Off unless `Email:Enabled` is true; a failed email is logged and never undoes the action.

### Security

- See [security.md](security.md).

## User journeys

- **Customer:** open `/{slug}`, choose a location, register or sign in, book, pay the deposit, pre-order food, pay the bill. Cashfree confirms through the result page and the webhook.
- **Staff:** sign in, choose a location, seat guests, serve or cancel orders, mark completed or no-show.
- **Manager:** staff work, plus maintain menu, tables, locations, restaurant details and charges.
- **Administrator:** sign in at `/admin/login`, create restaurants and users, refund payments, watch the security log and unblock addresses.

Flow details: [architecture.md](architecture.md). Addresses: [api.md](api.md).

### Performance monitoring

- Administrators see Core Web Vitals (LCP, INP, CLS), FCP, TTFB, page load time, API timings and failure rates, and script errors from real visitors, with a date range, a route filter and a metric to rank pages by. Visitors are not identified. See [security.md](security.md).

## Status

| Area                                                                                                                                           | Status                  | Notes                                                                                                                                                                       |
| ---------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Restaurants, locations, per-location menus and tables                                                                                          | Implemented             |                                                                                                                                                                             |
| Table booking, change, cancel, deposit, cancellation refund                                                                                    | Implemented             | Refund retry button when Cashfree could not be reached                                                                                                                      |
| Food pre-order and Cashfree payment, advance settlement                                                                                        | Implemented             |                                                                                                                                                                             |
| Real user monitoring and performance dashboard                                                                                                 | Built, not yet verified | Code written and the browser script tested with Node. The .NET build, the SQL script and the dashboard were not run in the agent environment. See [testing.md](testing.md). |
| Admin refund of a whole payment                                                                                                                | Implemented, limited    | Does not change the food order's status or cancel a booking. A refunded food payment makes its order unpaid again (an order counts as paid while it has a Paid payment)     |
| Email notifications                                                                                                                            | Implemented             | Off by default                                                                                                                                                              |
| Security monitoring, risk scoring, sign-in limits, admin unblock                                                                               | Implemented             | Counts are kept per server (see below)                                                                                                                                      |
| Sign-in at `/admin/login` and `/{slug}/{locationSlug}/login`                                                                                   | Implemented             |                                                                                                                                                                             |
| Old `/{slug}/Login` address and links that point at it                                                                                         | **Broken**              | No page exists; see [api.md](api.md) and [changelog.md](changelog.md)                                                                                                       |
| Booking review page                                                                                                                            | Partial                 | One page (day, guests, time, confirm) with a summary card; no separate review page                                                                                          |
| Copy menu from another location                                                                                                                | Planned                 | A new location starts with an empty menu                                                                                                                                    |
| Change-password page                                                                                                                           | Not built               | The owner reports the old committed admin password was changed                                                                                                              |
| Webhook timestamp (replay) window                                                                                                              | Not built               | Signature and amount are checked; timestamps are not                                                                                                                        |
| ML anomaly detection, CAPTCHA (left out on request), alert emails for security events, food-order confirmation emails, booking reminder emails | Not built               |                                                                                                                                                                             |
| `DineBook.API` (REST project for restaurants and orders)                                                                                       | Planned, does not exist |                                                                                                                                                                             |
| Automated tests                                                                                                                                | Not built               | Owner decision: not needed for now                                                                                                                                          |

## Limits to know

- Menus, bookings and tables are per location. Tax and access-fee rates, and the opening hours, are per restaurant. Payments are per food order (or per booking deposit).
- The booking forms accept guests up to the chosen location's largest party. Standard tables seat the location's table sizes; private dining rooms seat the location's private range. Each location saves these in its own booking settings.
- Security counts and the 30-second risk cache are kept per server. Behind a load balancer, limits apply slightly differently on each server.
- The Content-Security-Policy is enforced. Check checkout (Cashfree) in a browser after any change to scripts or frames.
