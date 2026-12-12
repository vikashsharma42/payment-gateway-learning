using System;

namespace DineBook.Payments.Configuration
{
    // One restaurant's Cashfree account. It is read from the database for each payment call, never from configuration files.
    // Environment is "sandbox" or "production".
    public sealed record CashfreeCredentials(string AppId, string SecretKey, string Environment)
    {
        public const string ApiVersion = "2023-08-01";

        // Sandbox is for testing, production takes real money. Any other value is refused rather than guessed.
        public string BaseUrl
        {
            get
            {
                if (string.Equals(Environment, "production", StringComparison.OrdinalIgnoreCase))
                    return "https://api.cashfree.com/pg";

                if (string.Equals(Environment, "sandbox", StringComparison.OrdinalIgnoreCase))
                    return "https://sandbox.cashfree.com/pg";

                throw new InvalidOperationException("The restaurant's Cashfree environment must be sandbox or production.");
            }
        }
    }
}
