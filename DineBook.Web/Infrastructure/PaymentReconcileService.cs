using DineBook.Application.Services.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // Checks payments that no webhook has settled, so a lost webhook never leaves a payment pending
    public sealed class PaymentReconcileService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<PaymentReconcileService> _logger;

        public PaymentReconcileService(IServiceScopeFactory scopes, ILogger<PaymentReconcileService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var payments = scope.ServiceProvider.GetRequiredService<IPaymentService>();
                    var checkedCount = await payments.ReconcileStalePendingAsync(stoppingToken);
                    if (checkedCount > 0)
                        _logger.LogInformation("Reconciled {Count} pending payment(s)", checkedCount);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Payment reconciliation run failed");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
