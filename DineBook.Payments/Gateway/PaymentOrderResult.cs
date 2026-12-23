namespace DineBook.Payments.Gateway
{
    public record PaymentOrderResult(string OrderId, string PaymentSessionId, decimal Amount, string Currency);
}
