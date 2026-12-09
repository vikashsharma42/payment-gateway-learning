using DineBook.Application.Services.Interface;
using DineBook.Domain.Entities;
using DineBook.Email;
using DineBook.Email.EmailModels;
using DineBook.Infrastructure.Database;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Application.Services
{
    public sealed class EmailOutbox : IEmailOutbox
    {
        private readonly ApplicationDbContext _db;
        private readonly IEmailService _email;

        public EmailOutbox(ApplicationDbContext db, IEmailService email)
        {
            _db = db;
            _email = email;
        }

        public async Task EnqueueAsync(BaseEmailModel model, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(model);

            // The email is rendered now, so the outbox holds the exact text that was approved in the change
            var message = await _email.RenderAsync(model, ct);
            var outbox = new OutboxMessage(message.To, message.Subject, message.HtmlBody, DateTimeOffset.UtcNow);
            _db.OutboxMessages.Add(outbox);
        }
    }
}
