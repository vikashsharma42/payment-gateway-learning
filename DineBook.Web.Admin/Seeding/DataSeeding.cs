using DineBook.Application.Configuration;
using DineBook.Application.DependencyInjection;
using DineBook.Application.Security;
using DineBook.Application.Services;
using DineBook.Application.Services.Interface;
using DineBook.Common.DataTables.Implementation;
using DineBook.Common.Filters;
using DineBook.Common.ModelBinders;
using DineBook.Email;
using DineBook.Infrastructure.Database;
using DineBook.Infrastructure.DependencyInjection;
using DineBook.Payments.DependencyInjection;
using DineBook.Pdf;
using DineBook.Web.Admin.Helpers;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.CookiePolicy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.RateLimiting;
using System.Threading.Tasks;
using WebMarkupMin.AspNet.Common.Compressors;
using WebMarkupMin.AspNetCoreLatest;

namespace DineBook.Web.Admin.Seeding
{
    internal static class DataSeeding
    {
        // Called by Program.cs before the host runs, so startup never blocks on the database
        internal static async Task SeedDataAsync(IServiceProvider services, IHostEnvironment environment)
        {
            await using var scope = services.CreateAsyncScope();

            // Seed first admin (from user-secrets) when no admin exists yet
            await scope.ServiceProvider.GetRequiredService<AdminAccountSeeder>().SeedAsync();

            // Locations saved before booking settings existed get the standard limits, so they can take bookings
            await DiningSeeder.AddMissingBookingSettingsAsync(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());

            // Seed sample restaurants in development
            if (environment.IsDevelopment())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                var protector = scope.ServiceProvider.GetRequiredService<IPaymentSecretProtector>();
                var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

                // The developer's own keys, from user-secrets. Without sandbox keys a placeholder is saved, which cannot take payments.
                var sandbox = ReadSeedKeys(configuration, "Cashfree:Sandbox", protector)
                    ?? new SeedCashfreeKeys("SAMPLE-APP-ID", protector.Protect("sample-secret-replace-me"));
                var production = ReadSeedKeys(configuration, "Cashfree:Production", protector)
                    ?? new SeedCashfreeKeys("SAMPLE-APP-ID", protector.Protect("sample-secret-replace-me"));

                await DiningSeeder.SeedAsync(db, sandbox, production);

                // Sample menus go on the sample locations, so this runs after them (development only)
                await scope.ServiceProvider.GetRequiredService<AdminAccountSeeder>().SeedSampleMenusAsync();
            }
        }

        // Null unless both the app id and the secret key are configured
        private static SeedCashfreeKeys ReadSeedKeys(IConfiguration configuration, string section, IPaymentSecretProtector protector)
        {
            var appId = configuration[$"{section}:AppId"];
            var secretKey = configuration[$"{section}:SecretKey"];

            return string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(secretKey)
                ? null
                : new SeedCashfreeKeys(appId.Trim(), protector.Protect(secretKey.Trim()));
        }
    }
}
