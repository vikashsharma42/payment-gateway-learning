using DineBook.Application.Services.Interface;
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

        public RefundRetryService(IServiceScopeFactory scopes, ILogger<RefundRetryService> logger)
        {
            _scopes = scopes;
            _logger = logger;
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
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Refund retry run failed");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
