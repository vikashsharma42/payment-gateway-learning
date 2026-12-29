using DineBook.Application.Services.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Infrastructure
{
    // Releases bookings still waiting for their deposit after the deposit window has closed, so their tables and
    // the guest's time slot are not left in a waiting state. A late payment is refunded by the deposit decision.
    public sealed class ReservationHoldExpiryService : BackgroundService
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<ReservationHoldExpiryService> _logger;

        public ReservationHoldExpiryService(IServiceScopeFactory scopes, ILogger<ReservationHoldExpiryService> logger)
        {
            _scopes = scopes;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var reservations = scope.ServiceProvider.GetRequiredService<IReservationService>();
                    var released = await reservations.ReleaseExpiredDepositHoldsAsync(stoppingToken);
                    if (released > 0)
                        _logger.LogInformation("Hold expiry released {Count} booking(s) that were not paid in time", released);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // Logged, then tried again on the next run; the bookings stay as they are until then
                    _logger.LogError(ex, "Hold expiry run failed");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
