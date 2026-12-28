namespace DineBook.Payments.Gateway
{
    // Turns Cashfree's status strings into enums once, at the gateway boundary.
    // Anything not listed (or missing) becomes Unknown, so a new Cashfree value never matches an action by accident.
    public static class CashfreeStatus
    {
        public static CashfreeOrderStatus ParseOrderStatus(string value) => value switch
        {
            "ACTIVE" => CashfreeOrderStatus.Active,
            "PAID" => CashfreeOrderStatus.Paid,
            "EXPIRED" => CashfreeOrderStatus.Expired,
            "TERMINATION_REQUESTED" => CashfreeOrderStatus.TerminationRequested,
            "TERMINATED" => CashfreeOrderStatus.Terminated,
            _ => CashfreeOrderStatus.Unknown
        };

        public static CashfreeAttemptStatus ParseAttemptStatus(string value) => value switch
        {
            "SUCCESS" => CashfreeAttemptStatus.Success,
            "PENDING" => CashfreeAttemptStatus.Pending,
            "NOT_ATTEMPTED" => CashfreeAttemptStatus.NotAttempted,
            "FLAGGED" => CashfreeAttemptStatus.Flagged,
            "USER_DROPPED" => CashfreeAttemptStatus.UserDropped,
            "FAILED" => CashfreeAttemptStatus.Failed,
            "VOID" => CashfreeAttemptStatus.Void,
            "CANCELLED" => CashfreeAttemptStatus.Cancelled,
            _ => CashfreeAttemptStatus.Unknown
        };

        public static CashfreeRefundStatus ParseRefundStatus(string value) => value switch
        {
            "PENDING" => CashfreeRefundStatus.Pending,
            "SUCCESS" => CashfreeRefundStatus.Success,
            "CANCELLED" => CashfreeRefundStatus.Cancelled,
            _ => CashfreeRefundStatus.Unknown
        };
    }
}
