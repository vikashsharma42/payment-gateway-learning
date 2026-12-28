namespace DineBook.Domain.Enums
{
    // Why a payment was made. A payment belongs to exactly one of its purpose's transactions.
    public enum PaymentPurpose
    {
        ReservationDeposit,
        FoodOrderPayment
    }
}
