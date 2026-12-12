namespace DineBook.Application.Security
{
    // Encrypts a restaurant's Cashfree secret key before it is stored, and decrypts it when a payment needs it.
    // The implementation is in the web host (ASP.NET Data Protection). Plain text is never stored.
    public interface IPaymentSecretProtector
    {
        string Protect(string plainText);

        string Unprotect(string protectedText);
    }
}
