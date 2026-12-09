using DineBook.Domain.Abstractions;
using DineBook.Domain.Validation;
using System;

namespace DineBook.Domain.Entities
{
    // An email waiting to be sent. Written in the same save as the change it belongs to, so a crash after the save
    // never loses the email. A background job sends it and records the result.
    public class OutboxMessage : Entity
    {
        // Sending is retried this many times, then the message is kept for a person to look at
        public const int MaxAttempts = 10;

        // Required by EF Core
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

        // Waits longer after each failure: 2, 4, 8 ... up to an hour
        public void MarkFailed(string error, DateTimeOffset nowUtc)
        {
            Attempts++;
            LastError = (error ?? string.Empty).Length > 1000 ? error.Substring(0, 1000) : error;
            var waitMinutes = Math.Min(60, Math.Pow(2, Attempts));
            NextAttemptDateTime = nowUtc.AddMinutes(waitMinutes);
        }
    }
}
