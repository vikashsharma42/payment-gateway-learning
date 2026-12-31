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

namespace DineBook.Web.Admin.Extensions
{
    public static class IApplicationBuilderExtensions
    {
        // Error pages in development; error handling, cookie policy and HSTS elsewhere
        public static void UseAdminErrorPages(this IApplicationBuilder app, IWebHostEnvironment environment)
        {
            if (environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage(new DeveloperExceptionPageOptions
                {
                    SourceCodeLineCount = 5
                });
            }
            else
            {
                app.UseExceptionHandler("/Error/500");
                app.UseStatusCodePagesWithReExecute("/Error/{0}");

                // Configure cookie policies for security.
                // MinimumSameSitePolicy is Lax, not Strict. A Strict minimum upgraded the DineBook.Auth cookie
                // (set to Lax on purpose above) to Strict in production, so the browser dropped it on the
                // cross-site return from Cashfree to /Customer/Reservations and the customer looked signed out.
                // A Lax minimum never lowers a cookie: the antiforgery, staff and restaurant cookies that
                // set Strict themselves stay Strict.
                app.UseCookiePolicy(new CookiePolicyOptions
                {
                    HttpOnly = HttpOnlyPolicy.Always,
                    MinimumSameSitePolicy = SameSiteMode.Lax,
                    Secure = CookieSecurePolicy.Always
                });

                app.UseResponseCaching();
                app.UseHsts();
            }
        }

        // Behind a load balancer the visitor's address is in X-Forwarded-For. Without this, every visitor
        // looks like the proxy and shares one rate-limit bucket. Trust the header only behind a proxy that sets it.
        public static void UseAdminForwardedHeaders(this IApplicationBuilder app, IConfiguration configuration)
        {
            if (configuration.GetValue<bool>("Proxy:TrustForwardedHeaders"))
            {
                var forwarded = new ForwardedHeadersOptions
                {
                    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
                };
                forwarded.KnownIPNetworks.Clear();
                forwarded.KnownProxies.Clear();
                app.UseForwardedHeaders(forwarded);
            }
        }

        // Static files: versioned CSS and JavaScript are cached for a year, images and fonts for a day,
        // everything else for an hour (see CacheControlFor)
        public static void UseAdminStaticFiles(this IApplicationBuilder app)
        {
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = StaticContentTypes(),
                OnPrepareResponse = context =>
                {
                    context.Context.Response.Headers["Cache-Control"] = CacheControlFor(context.Context.Request);
                }
            });
        }

        // Files with a version in the query (asp-append-version adds ?v=<hash>) change name whenever their content
        // changes, so browsers may keep them for a year. Images and fonts keep their names, so a day is safe.
        private static string CacheControlFor(HttpRequest request)
        {
            if (request.Query.ContainsKey("v"))
            {
                return "public, max-age=31536000, immutable";
            }

            var path = request.Path.Value ?? string.Empty;
            if (path.StartsWith("/img/", StringComparison.Ordinal) || path.StartsWith("/fonts/", StringComparison.Ordinal))
            {
                return "public, max-age=86400";
            }

            return "public, max-age=3600";
        }

        // The static file server does not know the AVIF type by default
        private static FileExtensionContentTypeProvider StaticContentTypes()
        {
            var provider = new FileExtensionContentTypeProvider();
            provider.Mappings[".avif"] = "image/avif";
            return provider;
        }
    }
}
