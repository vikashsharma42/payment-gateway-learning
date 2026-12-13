using DineBook.Domain.Entities;
using DineBook.Email;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // Sends the emails written to the outbox. A message is marked sent only after the provider accepts it.
    public sealed class EmailOutboxSenderService : BackgroundService
    {
        private const int BatchSize = 20;

        // A claimed message is hidden from other instances for this long. If the instance stops while sending,
        // the message becomes due again after the claim expires (at least once, never two sends at the same time).
        private static readonly TimeSpan ClaimLength = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<EmailOutboxSenderService> _logger;

        public EmailOutboxSenderService(IServiceScopeFactory scopes, ILogger<EmailOutboxSenderService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SendBatchAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Email outbox run failed");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }

        private async Task SendBatchAsync(CancellationToken ct)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var sender = scope.ServiceProvider.GetRequiredService<IEmailSender>();

            // Email is off: leave queued mail queued, so it is sent once email is on again
            if (sender is DisabledEmailSender)
                return;

            var now = DateTimeOffset.UtcNow;
            var dueIds = await db.OutboxMessages
                .Where(m => m.SentDateTime == null && m.Attempts < OutboxMessage.MaxAttempts && m.NextAttemptDateTime <= now)
                .OrderBy(m => m.CreatedDateTime)
                .Select(m => m.Id)
                .Take(BatchSize)
                .ToListAsync(ct);

            foreach (var id in dueIds)
            {
                // Claim: one conditional update moves the next attempt out. Only the instance that changes the row sends it.
                var claimed = await db.OutboxMessages
                    .Where(m => m.Id == id && m.SentDateTime == null && m.NextAttemptDateTime <= now)
                    .ExecuteUpdateAsync(s => s.SetProperty(m => m.NextAttemptDateTime, now.Add(ClaimLength)), ct);
                if (claimed == 0)
                    continue;

                var message = await db.OutboxMessages.FirstAsync(m => m.Id == id, ct);
                try
                {
                    await sender.SendAsync(new EmailMessage(message.ToAddress, message.Subject, message.HtmlBody), ct);
                    message.MarkSent(DateTimeOffset.UtcNow);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    message.MarkFailed(ex.Message, DateTimeOffset.UtcNow);
                    _logger.LogWarning(ex, "Email {MessageId} could not be sent (attempt {Attempts})", message.Id, message.Attempts);
                    if (message.Attempts >= OutboxMessage.MaxAttempts)
                        _logger.LogError("Email {MessageId} was not sent after {Attempts} attempts and will not be retried", message.Id, message.Attempts);
                }

                await db.SaveChangesAsync(ct);
            }
        }
    }
}
