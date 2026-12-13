namespace DineBook.Application.Configuration
{
    /// <summary>
    /// Real user monitoring: browser performance samples stored in the local database.
    /// Enabled turns the browser script and the collection endpoint on or off.
    /// SampleRate is the share of page views measured (0 to 1). Use a lower value on a busy production server.
    /// RetentionDays is how long samples are kept before the clean-up service deletes them.
    /// </summary>
    public sealed class MonitoringOptions
    {
        public const string SectionName = "Monitoring";

        public bool Enabled { get; set; } = true;

        public double SampleRate { get; set; } = 1.0;

        public int RetentionDays { get; set; } = 30;
    }
}
