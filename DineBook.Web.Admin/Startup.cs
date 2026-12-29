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
            // Razor Pages. Everything under /Admin needs the admin role, except sign-in and sign-out.
            services.AddHostedService<SecurityLogCleanupService>();
            services.AddDataTables();

            // Shared input rules: trim whitespace from every string, and refuse script-like input outside AllowHtml fields
            services.Configure<MvcOptions>(options => options.ModelBinderProviders.Insert(0, new StringTrimModelBinderProvider()));

            services.AddRazorPages(options =>
            {
                options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
                options.Conventions.AllowAnonymousToPage("/Admin/Login");
                options.Conventions.AllowAnonymousToPage("/Staff/LocationLogin");
                options.Conventions.AddPageRoute("/Staff/LocationLogin", "{slug}/login");
                options.Conventions.AllowAnonymousToPage("/Admin/Logout");

                // Each dashboard is limited to its own role. Restaurant scope is checked on each page.
                options.Conventions.AuthorizeFolder("/Staff", "StaffArea");

                // Staff and managers: /{restaurant}/{location} is the dashboard; the old dashboard address still works
                options.Conventions.AddPageRoute("/Dashboard", "{slug}/{locationSlug}/dashboard");

                // Prevents cross-site scripting (XSS) attacks
                options.Conventions.ConfigureFilter(new ValidateXssFilter());
            }).AddMvcOptions(options =>
            {
                // Convert unhandled DomainException on POST into a toast and redirect.
                options.Filters.Add<DomainErrorPageFilter>();
                options.Filters.Add<AjaxModelValidationFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumDisplayConverter());
            });

            services.AddRouting(options =>
            {
                options.LowercaseUrls = true; // Use lowercase URLs
                options.LowercaseQueryStrings = false;
                options.AppendTrailingSlash = false; // Disable trailing slashes
            });

            services.AddDataTables(options =>
            {
                var filterJson = options.ValueProvider.GetValue("filterJson").FirstValue ?? "{}";
                return JsonSerializer.Deserialize<IDictionary<string, object>>(filterJson);
            }, true);

            services.AddWebMarkupMin(options =>
            {
                options.AllowMinificationInDevelopmentEnvironment = false;
                options.AllowCompressionInDevelopmentEnvironment = false;
                options.DisablePoweredByHttpHeaders = true;
            }).AddHtmlMinification(options =>
            {
                options.MinificationSettings.RemoveEmptyAttributes = true;
                options.MinificationSettings.RemoveJsTypeAttributes = true;
                options.MinificationSettings.RemoveOptionalEndTags = true;
                options.MinificationSettings.RemoveRedundantAttributes = false;
                options.MinificationSettings.RemoveTagsWithoutContent = false;
                options.MinificationSettings.RemoveHttpProtocolFromAttributes = true;
                options.MinificationSettings.RemoveHttpsProtocolFromAttributes = false;
                options.MinificationSettings.RemoveHtmlComments = true;
                options.MinificationSettings.RemoveHtmlCommentsFromScriptsAndStyles = true;
            }).AddHttpCompression(options =>
            {
                options.CompressorFactories =
                [
                    new BuiltInBrotliCompressorFactory(new BuiltInBrotliCompressionSettings{Level = CompressionLevel.SmallestSize}),
                    new DeflateCompressorFactory(new DeflateCompressionSettings{Level = CompressionLevel.Fastest}),
                    new GZipCompressorFactory(new GZipCompressionSettings{Level = CompressionLevel.Fastest})
                ];
            });


            // ProblemDetails for JSON requests, and the one place where unhandled exceptions are logged (see GlobalExceptionHandler)
            services.AddProblemDetails();
            services.AddExceptionHandler<GlobalExceptionHandler>();

            // Response caching is used by the error pages in production
            services.AddResponseCaching();

            // Brotli for clients that accept it, Gzip for the rest. Static files (CSS, JavaScript, SVG, fonts) carry
            // no secrets, so they are compressed over HTTPS as well. HTML pages are not compressed by default:
            // a compressed page that carries an antiforgery token can leak it (the BREACH attack). Set
            // Compression:CompressHtmlOverHttps to true only where that risk is accepted, or where a reverse proxy
            // terminates TLS and compresses pages itself.
            var compressHtmlOverHttps = _configuration.GetValue<bool>("Compression:CompressHtmlOverHttps");
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;

                // Providers are tried in order, so Brotli is preferred whenever the client accepts it
                options.Providers.Add<BrotliCompressionProvider>();
                options.Providers.Add<GzipCompressionProvider>();
                options.MimeTypes = ResponseCompressionDefaults.MimeTypes
                    .Where(type => compressHtmlOverHttps || !string.Equals(type, "text/html", StringComparison.OrdinalIgnoreCase))
                    .ToArray();
            });
            services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);

            // Short-lived cache for the per-address risk checks
            services.AddMemoryCache();

            // Antiforgery tokens for form posts. The cookie is strict: it is never sent on requests from other sites.
            services.AddAntiforgery(options =>
            {
                options.Cookie.Name = "DineBook.Staff.Antiforgery";  // one name per app: both run on localhost, where cookies are shared across ports
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.HeaderName = "RequestVerificationToken";
            });

            // Cookie Authentication for Razor Pages
            services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(options =>
                {
                    // Sign-in addresses: /admin/login for administrators, /{restaurant}/{location}/login for everyone else.
                    // See SignInRedirect for how a visitor without a session is sent to the right one.
                    options.Events.OnRedirectToLogin = context =>
                    {
                        context.Response.Redirect(SignInRedirect.Url(context.Request, denied: false));
                        return Task.CompletedTask;
                    };
                    options.Events.OnRedirectToAccessDenied = context =>
                    {
                        context.Response.Redirect(SignInRedirect.Url(context.Request, denied: true));
                        return Task.CompletedTask;
                    };

                    options.Cookie.Name = "DineBook.Admin.Auth";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;

                    // Lax, not Strict: the payment gateway sends the browser back to /Customer/Reservations with a
                    // cross-site navigation, and browsers drop Strict cookies on that request, so the customer
                    // looked signed out after paying. Lax still sends the cookie on top-level GET navigations
                    // only; cross-site POSTs (CSRF) do not get it, and form posts are also checked by antiforgery.
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.IsEssential = true;

                    options.ExpireTimeSpan = TimeSpan.FromDays(7);
                    options.SlidingExpiration = true;

                    // Checked on every request: a session ends when its account is off, or its role or restaurant has changed
                    options.Events.OnValidatePrincipal = async context =>
                    {
                        var principal = context.Principal!;
                        var db = context.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();

                        var current = long.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), NumberStyles.Integer, CultureInfo.InvariantCulture, out var userId)
                            ? await db.ApplicationUsers.AsNoTracking()
                                .Where(u => u.Id == userId)
                                .Select(u => new { IsActive = u.Status == DineBook.Domain.Enums.Status.Active, Role = u.Roles.Select(r => r.Role).FirstOrDefault(), u.RestaurantId, LocationId = u.Roles.Select(r => r.LocationId).FirstOrDefault() })
                                .FirstOrDefaultAsync(context.HttpContext.RequestAborted)
                            : null;

                        var stillValid = current is not null
                            && current.IsActive
                            && principal.FindFirstValue(ClaimTypes.Role) == current.Role.ToString()
                            && principal.FindFirstValue(UserClaimsFactory.RestaurantIdClaim) == current.RestaurantId?.ToString(CultureInfo.InvariantCulture)
                            && principal.FindFirstValue(UserClaimsFactory.LocationIdClaim) == current.LocationId?.ToString(CultureInfo.InvariantCulture);

                        if (!stillValid)
                        {
                            context.RejectPrincipal();
                            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                        }
                    };
                });

            // Authorization
            services.AddAuthorization(options =>
            {
                options.AddPolicy("AdminOnly", policy => policy.RequireRole(AppRoles.AdminRole));

                // Staff work the floor and managers can do the same, so both may open the staff pages
                options.AddPolicy("StaffArea", policy => policy.RequireRole(AppRoles.StaffRole, AppRoles.ManagerRole));
            });

            // Rate limits. Only POST requests are counted; reads are never limited.
            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                // Sign-in and sign-up, per client address. Strict enough against password guessing,
                // loose enough that a whole office or mobile network behind one address is not locked out.
                options.AddPolicy("auth", context =>
                    context.Request.Method == HttpMethods.Post
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            "ip:" + ClientKey(context),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 20,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            })
                        : RateLimitPartition.GetNoLimiter("read"));

                // Live "is this email free" check while typing. It answers for any address, so it gets its own budget per client.
                options.AddPolicy("emailcheck", context =>
                    context.Request.Method == HttpMethods.Get && IsEmailCheck(context)
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            "email:" + ClientKey(context),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 60,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            })
                        : RateLimitPartition.GetNoLimiter("read"));

                // Browser performance samples (Pages/Telemetry/Collect). A page view sends at most a few batches,
                // so this is generous per address, and it limits abuse of the endpoint.
                options.AddPolicy("telemetry", context =>
                    context.Request.Method == HttpMethods.Post
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            "ip:" + ClientKey(context),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 300,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            })
                        : RateLimitPartition.GetNoLimiter("read"));

                // Payment provider callbacks, per client address. Cashfree sends a few events per order, and retries
                // failed deliveries, so this is far above normal traffic. A flood of requests is cut off before the HMAC check.
                options.AddPolicy("webhook", context =>
                    context.Request.Method == HttpMethods.Post
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            "ip:" + ClientKey(context),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 300,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            })
                        : RateLimitPartition.GetNoLimiter("read"));

                // Bookings, orders, cancel and payment, per signed-in account (or per address when anonymous).
                // A customer can retry a failed payment straight away.
                options.AddPolicy("checkout", context =>
                    context.Request.Method == HttpMethods.Post
                        ? RateLimitPartition.GetFixedWindowLimiter(
                            ClientPartitionKey(context),
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = 30,
                                Window = TimeSpan.FromMinutes(1),
                                QueueLimit = 0
                            })
                        : RateLimitPartition.GetNoLimiter("read"));
            });

            // Cookies are encrypted with these keys. Every server must share them, or a sign-in made on one server
            // cannot be read by another. Set DataProtection:KeysPath to a folder all servers can reach.
            var dataProtection = services.AddDataProtection().SetApplicationName("DineBook");
            var keysPath = _configuration["DataProtection:KeysPath"];
            if (!string.IsNullOrWhiteSpace(keysPath))
                dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

            // Database, payments and application services
            services.AddApplicationDatabase(_configuration);
            services.AddCashfreePayments();
            services.AddSingleton<IPaymentSecretProtector, PaymentSecretProtector>();
            services.AddDineBookApplication();

            // HTTP Context Accessor
            services.AddHttpContextAccessor();

            // Picture markup for photos (AVIF and WebP sources, responsive sizes)
            services.AddSingleton<ResponsiveImage>();
            services.AddDineBookPdf();
            services.AddSingleton<IBillLogoProvider, WebRootBillLogoProvider>();

            // Web-specific Cookie Authentication Service
            services.AddScoped<IWebAuthenticationService, WebAuthenticationService>();
            services.AddScoped<ICurrentUserProvider, HttpContextCurrentUserProvider>();

            // Site configuration
            services.AddSiteOptions(_configuration);

            // Real user monitoring settings (Monitoring section)
            services.AddMonitoringOptions(_configuration);

            // Dining configuration
            services.AddDiningOptions(_configuration);

            // Email notifications
            services.AddEmailNotifications(_configuration);
        }

        public void Configure(IApplicationBuilder app)
        {
            // Seeding runs in Program.cs, awaited before the host starts. Database scripts must already be applied.

            if (_environment.IsDevelopment())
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

            // Behind a load balancer the visitor's address is in X-Forwarded-For. Without this, every visitor
            // looks like the proxy and shares one rate-limit bucket. Trust the header only behind a proxy that sets it.
            if (_configuration.GetValue<bool>("Proxy:TrustForwardedHeaders"))
            {
                var forwarded = new ForwardedHeadersOptions
                {
                    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
                };
                forwarded.KnownIPNetworks.Clear();
                forwarded.KnownProxies.Clear();
                app.UseForwardedHeaders(forwarded);
            }

            app.UseSecurityHeaders(_environment.IsDevelopment());

            // Attack detection, scanner and probe refusal, and per-address risk checks before any page runs
            app.UseMiddleware<SecurityMiddleware>();
            app.UseHttpsRedirection();

            // Compresses responses (Brotli, else Gzip) for clients that accept them. Runs before static files.
            app.UseResponseCompression();
            // Static files: versioned CSS and JavaScript are cached for a year, images and fonts for a day,
            // everything else for an hour (see CacheControlFor)
            app.UseStaticFiles(new StaticFileOptions
            {
                ContentTypeProvider = StaticContentTypes(),
                OnPrepareResponse = context =>
                {
                    context.Context.Response.Headers["Cache-Control"] = CacheControlFor(context.Context.Request);
                }
            });
            app.UseRouting();

            // Authentication and authorization
            app.UseAuthentication();
            app.UseAuthorization();

            // Rate limiting
            app.UseRateLimiter();

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapRazorPages();

                // The platform root opens the administrator sign-in directly (there is no home page)
                endpoints.MapGet("/", context =>
                {
                    context.Response.Redirect("/Admin/Login");
                    return Task.CompletedTask;
                });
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

        // Per-account key for signed-in visitors, otherwise the client address
        private static string ClientPartitionKey(HttpContext context)
        {
            var account = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return account is null ? "ip:" + ClientKey(context) : "user:" + account;
        }

        // Client IP address
        private static bool IsEmailCheck(HttpContext context) =>
            string.Equals(context.Request.Query["handler"], "IsEmailAvailable", StringComparison.OrdinalIgnoreCase)
            || (context.Request.Path.Value?.EndsWith("/IsEmailAvailable", StringComparison.OrdinalIgnoreCase) ?? false);

        private static string ClientKey(HttpContext context) =>
            context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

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