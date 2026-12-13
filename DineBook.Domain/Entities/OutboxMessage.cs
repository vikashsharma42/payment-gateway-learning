using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    public class OutboxMessage : Entity
    {
        public const int MaxAttempts = 10;

        private OutboxMessage()
        {
        }

        public OutboxMessage(string toAddress, string subject, string htmlBody, DateTimeOffset nowUtc)
        {
            DomainValidation<string>.Ensure(toAddress, nameof(toAddress)).IsNotNullOrWhiteSpace().HasMaxLength(320);
            DomainValidation<string>.Ensure(subject, nameof(subject)).IsNotNullOrWhiteSpace().HasMaxLength(300);
            DomainValidation<string>.Ensure(htmlBody, nameof(htmlBody)).IsNotNullOrWhiteSpace();

            ToAddress = toAddress.Trim();
            Subject = subject.Trim();
            HtmlBody = htmlBody;
            CreatedDateTime = nowUtc;
            NextAttemptDateTime = nowUtc;
        }

        public string ToAddress { get; private set; }

        public string Subject { get; private set; }

        public string HtmlBody { get; private set; }

        public DateTimeOffset CreatedDateTime { get; private set; }

        public DateTimeOffset NextAttemptDateTime { get; private set; }

        public DateTimeOffset? SentDateTime { get; private set; }

        public int Attempts { get; private set; }

        public string LastError { get; private set; }

        public void MarkSent(DateTimeOffset nowUtc)
        {
            SentDateTime = nowUtc;
            LastError = null;
        }

        public void MarkFailed(string error, DateTimeOffset nowUtc)
        {
            Attempts++;
            LastError = (error ?? string.Empty).Length > 1000 ? error.Substring(0, 1000) : error;

            var waitMinutes = Math.Min(60, Math.Pow(2, Attempts));
            NextAttemptDateTime = nowUtc.AddMinutes(waitMinutes);
        }
    }
}
