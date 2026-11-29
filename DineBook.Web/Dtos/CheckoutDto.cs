namespace DineBook.Web.Dtos
{
    // The checkout form. The payer's email and phone come from the signed-in account, never from the form.
    public class CheckoutDto
    {
        // One key per checkout form. A double submit or a "back" resubmit sends the same key,
        // so the customer gets the same payment instead of a new one.
        public string IdempotencyKey { get; set; } = string.Empty;
    }
}
