using DineBook.Application.Configuration;
using DineBook.Application.Services.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Web.Admin.Infrastructure
{
    // Deletes security events older than the retention period, and browser performance samples older than
    // Monitoring:RetentionDays, so the tables do not grow without limit
    public sealed class SecurityLogCleanupService : BackgroundService
    {
        public const int RetentionDays = 30;

        private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

        private readonly IServiceScopeFactory _scopes;
        private readonly ILogger<SecurityLogCleanupService> _logger;
        private readonly IOptions<MonitoringOptions> _monitoring;

        public SecurityLogCleanupService(IServiceScopeFactory scopes, ILogger<SecurityLogCleanupService> logger, IOptions<MonitoringOptions> monitoring)
        {
            _scopes = scopes;
            _logger = logger;
            _monitoring = monitoring;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // Let the app finish starting before the first clean-up
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopes.CreateScope();
                    var security = scope.ServiceProvider.GetRequiredService<ISecurityService>();
                    var cutoff = DateTimeOffset.UtcNow.AddDays(-RetentionDays);

                    var removed = await security.DeleteEventsOlderThanAsync(cutoff, stoppingToken);

                    if (removed > 0)
                        _logger.LogInformation("Removed {Count} security events older than {Days} days", removed, RetentionDays);

                    var performance = scope.ServiceProvider.GetRequiredService<IPerformanceService>();
                    var days = _monitoring.Value.RetentionDays;
                    var samples = await performance.DeleteOlderThanAsync(DateTime.UtcNow.AddDays(-days), stoppingToken);

                    if (samples > 0)
                        _logger.LogInformation("Removed {Count} performance samples older than {Days} days", samples, days);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Security log clean-up failed; it will retry");
                }

                await Task.Delay(Interval, stoppingToken);
            }
        }
    }
}
