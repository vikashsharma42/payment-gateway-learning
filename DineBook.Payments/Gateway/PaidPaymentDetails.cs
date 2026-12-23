namespace DineBook.Payments.Gateway
{
    // The successful Cashfree payment of an order: its transaction id and method (for example upi)
    // RawJson is the payment object as Cashfree sent it
    public record PaidPaymentDetails(string TransactionId, string PaymentMethod, string RawJson = null);
}
