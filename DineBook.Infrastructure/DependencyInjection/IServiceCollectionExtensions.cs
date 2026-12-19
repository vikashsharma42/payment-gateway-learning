using DineBook.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace DineBook.Infrastructure.DependencyInjection
{
    public static class IServiceCollectionExtensions
    {
        /// <summary>
        /// Registers the database context against SQL Server.
        /// Connection string key: ConnectionStrings:DbConnection.
        /// </summary>
        public static IServiceCollection AddApplicationDatabase(this IServiceCollection services, IConfiguration configuration)
        {
            var connectionString = configuration.GetConnectionString("DbConnection");

            services.AddScoped<AuditInterceptor>();

            services.AddDbContext<ApplicationDbContext>((sp, options) =>
                options.AddInterceptors(sp.GetRequiredService<AuditInterceptor>())
                .UseSqlServer(
                    connectionString,
                    sqlServer =>
                    {
                        sqlServer.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorNumbersToAdd: null);

                        // SQL command timeout
                        sqlServer.CommandTimeout(30);
                    }));

            return services;
        }
    }
}
