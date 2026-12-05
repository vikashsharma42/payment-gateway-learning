namespace DineBook.Web.Helpers
{
    // Picks the badge colour for a booking, order or payment status, so the same word looks the same on every page.
    // Use in a page as: <span class="badge @StatusBadge.For(booking.Status)">@booking.Status</span>
    public static class StatusBadge
    {
        public static string For(object status) => status?.ToString() switch
        {
            "Confirmed" or "Paid" or "Served" or "Completed" => "text-bg-success",
            "Seated" => "text-bg-primary",
            "Pending" or "PendingPayment" or "AwaitingManagerConfirmation" or "Placed" or "Unpaid" => "text-bg-warning",
            "Cancelled" or "Failed" or "NoShow" => "text-bg-danger",
            _ => "text-bg-light"
        };
    }
}
