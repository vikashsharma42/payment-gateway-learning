using DineBook.Application.Services.Interface;
using DineBook.Domain.Enums;
using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // Retries deposit refunds that failed, so money owed back is not left waiting for an admin
    public sealed class RefundRetryService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<RefundRetryService> _logger;
        private readonly IConfiguration _configuration;
        private readonly AdminAlerter _alerter = new();

        public RefundRetryService(IServiceScopeFactory scopes, ILogger<RefundRetryService> logger, IConfiguration configuration)
        {
            _scopes = scopes;
            _logger = logger;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var payments = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                    var refunded = await payments.RetryPendingRefundsAsync(stoppingToken);
                    if (refunded > 0)
                        _logger.LogInformation("Refund retry sent {Count} refund(s)", refunded);

                    // A refund still pending after an hour has failed more than once
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var stuck = await db.Payments.CountAsync(
                        x => x.Status == PaymentStatus.RefundPending && x.UpdatedDateTime < DateTimeOffset.UtcNow.AddHours(-1),
                        stoppingToken);
                    if (stuck > 0)
                        await _alerter.AlertAsync(scope.ServiceProvider, _configuration, _logger, "Refunds are stuck",
                            $"{stuck} refund(s) have been pending for over an hour. Check the payments page.", stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    using var alertScope = _scopes.CreateScope();
                    await _alerter.AlertAsync(alertScope.ServiceProvider, _configuration, _logger, "Refund retry run failed",
                        ex.Message, stoppingToken);
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
