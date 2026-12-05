using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DineBook.Application.Configuration
{
    public static class MonitoringOptionsRegistration
    {
        /// <summary>
        /// Binds Monitoring options and fails at startup when a value is out of range.
        /// </summary>
        public static IServiceCollection AddMonitoringOptions(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddOptions<MonitoringOptions>()
                .Bind(configuration.GetSection(MonitoringOptions.SectionName))
                .Validate(o => o.SampleRate >= 0 && o.SampleRate <= 1,
                    "Monitoring:SampleRate must be between 0 and 1")
                .Validate(o => o.RetentionDays is >= 1 and <= 365,
                    "Monitoring:RetentionDays must be between 1 and 365")
                .ValidateOnStart();

            return services;
        }
    }
}
