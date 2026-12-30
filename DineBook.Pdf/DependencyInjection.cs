using DineBook.Application.Services.Interface;
using Microsoft.Extensions.DependencyInjection;

namespace DineBook.Pdf
{
    public static class PdfServiceCollectionExtensions
    {
        // Registers the bill generator. The host must also register an IBillLogoProvider.
        public static IServiceCollection AddDineBookPdf(this IServiceCollection services)
        {
            BillFonts.Register();
            services.AddScoped<IBillPdfService, BillPdfService>();
            return services;
        }
    }
}
