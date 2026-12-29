using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using DineBook.Customer;
using System.IO;

// The customer site. It has no seeding: the admin site (DineBook.Web.Admin) seeds the database at startup.
var host = Host.CreateDefaultBuilder(args)
    .ConfigureWebHostDefaults(webBuilder =>
    {
        webBuilder
            .UseContentRoot(Directory.GetCurrentDirectory())
            .UseWebRoot("wwwroot")
            .UseStartup<Startup>();
    })
    .Build();

await host.RunAsync();
