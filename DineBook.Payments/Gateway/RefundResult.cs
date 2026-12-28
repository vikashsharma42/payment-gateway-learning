namespace DineBook.Payments.Gateway
{
    // RawJson is the refund object as Cashfree sent it
    public record RefundResult(string RefundId, CashfreeRefundStatus Status, string RawJson = null)
    {
        public bool IsSuccess => Status == CashfreeRefundStatus.Success;
    }
}
