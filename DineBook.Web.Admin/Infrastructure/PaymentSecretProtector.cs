using DineBook.Application.Security;
using Microsoft.AspNetCore.DataProtection;

namespace DineBook.Web.Admin.Infrastructure
{
    // Encrypts restaurant Cashfree secret keys with ASP.NET Data Protection. The key ring is kept by the host;
    // on a new machine or after the keys are lost, saved secrets cannot be decrypted and must be entered again.
    public sealed class PaymentSecretProtector : IPaymentSecretProtector
    {
        private const string Purpose = "DineBook.Cashfree.SecretKey.v1";

        private readonly IDataProtector _protector;

        public PaymentSecretProtector(IDataProtectionProvider provider)
        {
            _protector = provider.CreateProtector(Purpose);
        }

        public string Protect(string plainText) => _protector.Protect(plainText);

        public string Unprotect(string protectedText) => _protector.Unprotect(protectedText);
    }
}
