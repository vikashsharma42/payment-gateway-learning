using Microsoft.Extensions.DependencyInjection;
using DineBook.Payments.Cashfree;
using DineBook.Payments.Gateway;
using System;

namespace DineBook.Payments.DependencyInjection
{
    public static class IServiceCollectionExtensions
    {
        // Registers the Cashfree gateway. Each restaurant's account (app id, secret key, environment) is in the
        // database and is passed to every call, so there are no Cashfree settings and no startup check here.
        public static IServiceCollection AddCashfreePayments(this IServiceCollection services)
        {
            // Timeout on every Cashfree call so a slow gateway cannot hold requests open
            services.AddHttpClient<IPaymentGateway, CashfreeGateway>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(20);
            });

            return services;
        }
    }
}
