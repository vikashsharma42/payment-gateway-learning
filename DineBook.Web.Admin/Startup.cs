using DineBook.Web.Admin.Extensions;
using DineBook.Web.Admin.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DineBook.Web.Admin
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