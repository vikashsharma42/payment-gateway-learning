using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using DineBook.Web.Admin;
using DineBook.Web.Admin.Seeding;
using System.IO;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureWebHostDefaults(webBuilder =>
    {
        webBuilder
            .UseContentRoot(Directory.GetCurrentDirectory())
            .UseWebRoot("wwwroot")
            .UseStartup<Startup>();
    })
    .Build();

// Seed the first admin (and development sample data) before the site starts taking requests
await DataSeeding.SeedDataAsync(host.Services, host.Services.GetRequiredService<IHostEnvironment>());

await host.RunAsync();
