namespace DineBook.Email.EmailModels
{
    // Tells the administrator about a background problem (stuck refunds, a failed background run)
    public sealed class AdminAlertEmailModel : BaseEmailModel
    {
        public AdminAlertEmailModel(string toAddress, string title, string details)
        {
            ToAddress = toAddress;
            Subject = $"DineBook alert: {title}";
            Title = title;
            Details = details;
        }

        public string Title { get; }

        public string Details { get; }
    }
}
