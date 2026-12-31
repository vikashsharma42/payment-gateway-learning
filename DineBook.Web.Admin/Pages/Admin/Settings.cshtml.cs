using DineBook.Application.Configuration;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.Extensions.Options;

namespace DineBook.Web.Admin.Pages.Admin
{
    // Platform settings, read only. Values come from configuration (appsettings.json and user secrets) and are changed there.
    public class SettingsModel : AppPageModel
    {
        private readonly IOptions<MonitoringOptions> _monitoring;

        public SettingsModel(IOptions<MonitoringOptions> monitoring)
        {
            _monitoring = monitoring;
        }

        public MonitoringOptions Monitoring => _monitoring.Value;
    }
}
