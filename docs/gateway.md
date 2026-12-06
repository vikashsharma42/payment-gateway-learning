# Cashfree gateway

How DineBook talks to Cashfree for booking deposits and food payments, and how the payment status is decided.
Code: `DineBook.Payments/Cashfree/CashfreeGateway.cs` (calls), `DineBook.Application/Services/PaymentService.cs` (decisions).

Sources: [Order statuses and payment status enums](https://www.cashfree.com/docs/api-reference/payments/enums), [Order and transaction lifecycle](https://docs.cashfree.com/docs/transaction-lifecycle), [Get order](https://www.cashfree.com/docs/api-reference/payments/latest/orders/get-order), [Get payments for an order](https://www.cashfree.com/docs/api-reference/payments/latest/payments/get-payments-for-order), [Terminate order](https://www.cashfree.com/docs/api-reference/payments/latest/orders/terminate-order).

## Calls we make

| Method                                       | Cashfree endpoint                                                  | Used for                                                                               |
| -------------------------------------------- | ------------------------------------------------------------------ | -------------------------------------------------------------------------------------- |
| `CreateOrderAsync`                           | `POST /orders`                                                     | Starts a payment (deposit or food). Returns the `payment_session_id` for the checkout. |
| `GetOrderStatusAsync`                        | `GET /orders/{id}`                                                 | Reads `order_status` when the result page loads.                                       |
| `GetPaymentAttemptStatusesAsync`             | `GET /orders/{cf_order_id}/payments`                               | Reads each attempt's `payment_status`.                                                 |
| `GetPaidPaymentAsync`                        | `GET /orders/{cf_order_id}/payments`                               | Finds the successful attempt for the receipt.                                          |
| `TerminateOrderAsync`                        | `PATCH /orders/{cf_order_id}` with `{"order_status":"TERMINATED"}` | Ends an abandoned order so it cannot be paid later.                                    |
| `CreateRefundAsync` / `GetRefundStatusAsync` | `POST /orders/{id}/refunds`, `GET /orders/{id}/refunds/{refundId}` | Refunds a deposit or food payment.                                                     |
| Webhook `PAYMENT_SUCCESS_WEBHOOK`            | Cashfree calls us                                                  | Marks a payment paid, after checking the signature and the amount.                     |

Our stored order id is Cashfree's merchant `order_id` (`order_<hex>`). The `/orders/{id}/payments` and terminate calls use the GUID `cf_order_id` instead, which the gateway reads from `GET /orders/{order_id}` first (`ResolveCfOrderIdAsync`). Refunds still use the merchant `order_id`.

Every call sends `x-client-id`, `x-client-secret` and `x-api-version`. Status reads retry transient errors (429 and 5xx) up to 3 times.

Cashfree's status strings are converted to enums once, in `CashfreeStatus` (`DineBook.Payments/Gateway/PaymentResults.cs`): `CashfreeOrderStatus`, `CashfreeAttemptStatus` and `CashfreeRefundStatus`. Any unlisted value becomes `Unknown`. `PaymentService` compares enums only.

## Order statuses (`order_status`)

| Status                  | Meaning                                     | What we do                                                                                          |
| ----------------------- | ------------------------------------------- | --------------------------------------------------------------------------------------------------- |
| `ACTIVE`                | Open for payment.                           | If the customer left the page (see below), terminate it. Otherwise show "Waiting for confirmation". |
| `PAID`                  | Cashfree verified the payment.              | Mark paid, confirm the deposit's booking, send the receipt. Amount must match what we asked for.    |
| `EXPIRED`               | Passed `order_expiry_time` without payment. | Mark the payment failed, release an unpaid booking.                                                 |
| `TERMINATION_REQUESTED` | Our terminate request is being processed.   | Do nothing yet. The next status check decides.                                                      |
| `TERMINATED`            | Ended by our terminate call.                | Mark the payment failed, release an unpaid booking.                                                 |

`CANCELLED` is **not** an order status. It is a payment-attempt status, set when a success arrives after the time to live and the money is reversed automatically.

## Payment attempt statuses (`payment_status`, from `GET /orders/{id}/payments`)

| Status          | Meaning                                                                                    |
| --------------- | ------------------------------------------------------------------------------------------ |
| `SUCCESS`       | Money captured. The order moves to `PAID`.                                                 |
| `PENDING`       | Sent to the bank, waiting for a response. Never terminate while this exists.               |
| `NOT_ATTEMPTED` | Created, bank acknowledgement pending. Never terminate while this exists.                  |
| `FLAGGED`       | High risk, awaiting manual approval. Never terminate while this exists.                    |
| `USER_DROPPED`  | The customer left the payment flow (closed the page, pressed back, closed the UPI screen). |
| `FAILED`        | Bank, customer or system failure. The customer may try again on the same order.            |
| `VOID`          | Not captured (pre-authorised cards, UPI mandates).                                         |
| `CANCELLED`     | A late success that was reversed.                                                          |

## The abandoned-payment rule

A customer who leaves the payment page does not end the order. Cashfree keeps it `ACTIVE`, so it could still be paid later. We end it:

1. Read the order's attempts.
2. If any attempt is `SUCCESS`, `PENDING`, `NOT_ATTEMPTED` or `FLAGGED`, do nothing. The payment may still complete.
3. If at least one attempt is `USER_DROPPED` and none is in progress, call `TerminateOrderAsync`.
4. If Cashfree answers `TERMINATED`, mark the payment failed. For a deposit, release the booking (it becomes `Cancelled`). The result page shows "Payment cancelled".
5. If Cashfree answers `TERMINATION_REQUESTED`, wait for the next status check.

An order with no attempts at all is left alone. The customer may simply not have started payment yet.

## Return from the payment page

There is no payment status page. Cashfree returns the customer to `/Payment/Result`, which only redirects:

| Payment after the status check                            | What happens                                                                                                                                                                                                                                                     |
| --------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Paid`                                                    | Deposit: to the booking, "Deposit paid". Food order: to My dining, "Payment successful".                                                                                                                                                                         |
| Not paid (pending, failed, cancelled, expired, abandoned) | The Cashfree order is terminated, the payment is marked failed, and a deposit's unpaid booking is released. Deposit: back to the booking page with "Payment was not completed, so your table was released". Food order: My dining, "Your order is still unpaid". |

A payment that completes after its booking was released is refunded in full by the existing deposit rules.

## Open points

- Retry on the same booking is removed for deposits. A cancelled deposit releases the booking, so the customer books again.
- Food orders can still be paid again through checkout, which creates a new order.
- The status names above come from Cashfree's documentation. Check the cancel path once in the sandbox before production.
- A customer who never returns and never pays: the order expires on Cashfree's side, and the booking is released by the existing reaper.
