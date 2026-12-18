namespace DineBook.Application.Services
{
    // Email addresses are compared in one form: trimmed and lower case.
    internal static class EmailText
    {
        public static string Normalize(string email) =>
            (email ?? string.Empty).Trim().ToLowerInvariant();
    }
}
