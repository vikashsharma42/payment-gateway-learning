using DineBook.Common.Domain;
using DineBook.Domain.Validation;
using System.Collections.Generic;

namespace DineBook.Domain.ValueObjects
{
    public sealed class Money : ValueObject
    {
        public const string DefaultCurrency = "INR";

        // Used by EF Core when it loads the row; values are set from the mapped columns
        private Money()
        {
        }

        public Money(decimal amount, string currency)
        {
            DomainValidation<decimal>.Ensure(amount).IsGreaterThanOrEqualTo(0m, "Amount cannot be negative.");
            DomainValidation<string>.Ensure(currency).IsNotNullOrWhiteSpace();
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        public Money Add(Money other)
        {
            DomainValidation<Money>.Ensure(other).IsNotNull();

            return new Money(Amount + other.Amount, Currency);
        }

        public Money Multiply(int quantity)
        {
            DomainValidation<int>.Ensure(quantity).IsGreaterThanOrEqualTo(0, "Quantity cannot be negative.");

            return new Money(Amount * quantity, Currency);
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }
}
