using DineBook.Common.Domain;
using DineBook.Domain.Validation;
using System.Collections.Generic;

namespace DineBook.Domain.ValueObjects
{
    public sealed class Money : ValueObject
    {
        public const string DefaultCurrency = "INR";

        private Money(decimal amount, string currency)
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

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }
}
