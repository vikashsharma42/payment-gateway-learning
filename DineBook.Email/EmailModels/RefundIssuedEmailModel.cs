namespace DineBook.Email.EmailModels
{
    public sealed class RefundIssuedEmailModel : BaseEmailModel
    {
        public RefundIssuedEmailModel(string toAddress, string orderReference, decimal amount)
        {
            ToAddress = toAddress;
            Subject = $"Your refund for order {orderReference} has been issued";
            OrderReference = orderReference;
            Amount = FormatMoney(amount);
        }

        public string OrderReference { get; }

        public string Amount { get; }
    }
}