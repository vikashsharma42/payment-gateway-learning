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
using DineBook.Web.Helpers;
using DineBook.Web.Infrastructure;
using DineBook.Web.Extensions;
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

namespace DineBook.Web
{
    public class Startup
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public Startup(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            // Each group lives in Extensions/IServiceCollectionExtensions.cs, in the same order as before
            services.AddAdminRazorPages();
            services.AddAdminDataTables();
            services.AddAdminWebMarkupMin();
            services.AddAdminErrorHandlingAndCompression(_configuration);
            services.AddAdminAuthentication();
            services.AddAdminRateLimiting();
            services.AddAdminDataProtection(_configuration);
            services.AddAdminApplicationServices(_configuration);
        }

        public void Configure(IApplicationBuilder app)
        {
            // Pipeline steps live in Extensions/IApplicationBuilderExtensions.cs
            // Seeding runs in Program.cs, awaited before the host starts. Database scripts must already be applied.

            app.UseAdminErrorPages(_environment);
            app.UseAdminForwardedHeaders(_configuration);

            app.UseSecurityHeaders(_environment.IsDevelopment());

            // Attack detection, scanner and probe refusal, and per-address risk checks before any page runs
            app.UseMiddleware<SecurityMiddleware>();
            app.UseHttpsRedirection();

            // Compresses responses (Brotli, else Gzip) for clients that accept them. Runs before static files.
            app.UseResponseCompression();
            app.UseAdminStaticFiles();
            app.UseRouting();

            // Authentication and authorization
            app.UseAuthentication();
            app.UseAuthorization();

            // Rate limiting
            app.UseRateLimiter();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();
            });
        }
    }
}
