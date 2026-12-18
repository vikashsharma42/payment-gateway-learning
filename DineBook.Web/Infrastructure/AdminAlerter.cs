using DineBook.Email;
using DineBook.Email.EmailModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // Tells the administrator about a background problem. Every problem is logged at Critical level. The email is sent
    // to Admin:Email at most once every six hours, so a stuck refund cannot flood the inbox.
    public sealed class AdminAlerter
    {
        private static readonly TimeSpan Cooldown = TimeSpan.FromHours(6);

        private DateTimeOffset _lastSent = DateTimeOffset.MinValue;

        public async Task AlertAsync(IServiceProvider services, IConfiguration configuration, ILogger logger,
            string title, string details, CancellationToken ct)
        {
            logger.LogCritical("ADMIN ALERT: {Title}. {Details}", title, details);

            var to = configuration["Admin:Email"];
            if (string.IsNullOrWhiteSpace(to) || DateTimeOffset.UtcNow - _lastSent < Cooldown)
                return;

            _lastSent = DateTimeOffset.UtcNow;
            try
            {
                await services.GetRequiredService<IEmailService>().SendAsync(new AdminAlertEmailModel(to, title, details), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "The admin alert email could not be sent");
            }
        }
    }
}
