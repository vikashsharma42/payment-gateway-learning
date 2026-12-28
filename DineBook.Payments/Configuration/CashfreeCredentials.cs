using System;

namespace DineBook.Payments.Configuration
{
    // One restaurant's Cashfree account.
    // Credentials are read from the database for each payment call.
    // Environment is "sandbox" or "production".
    public sealed record CashfreeCredentials(string AppId, string SecretKey, string Environment)
    {
        public const string ApiVersion = "2023-08-01";

        private const string SandboxUrl = "https://sandbox.cashfree.com/pg";
        private const string ProductionUrl = "https://api.cashfree.com/pg";

        public string BaseUrl
        {
            get
            {
                if (string.Equals(Environment, "sandbox", StringComparison.OrdinalIgnoreCase))
                    return SandboxUrl;

                if (string.Equals(Environment, "production", StringComparison.OrdinalIgnoreCase))
                    return ProductionUrl;

                throw new InvalidOperationException("The restaurant's Cashfree environment must be sandbox or production.");
            }
        }
    }
}