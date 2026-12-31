using DineBook.Pdf;
using Microsoft.AspNetCore.Hosting;
using System.IO;

namespace DineBook.Web.Admin.Helpers
{
    // Reads a restaurant's logo from wwwroot/img/restaurant/<slug>-logo.png (or .jpg). Returns null when there is none,
    // and the bill then prints without a logo.
    public sealed class WebRootBillLogoProvider : IBillLogoProvider
    {
        private static readonly string[] Extensions = { ".png", ".jpg" };

        private readonly IWebHostEnvironment _environment;

        public WebRootBillLogoProvider(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public byte[] LogoFor(string restaurantSlug)
        {
            if (string.IsNullOrWhiteSpace(restaurantSlug)
                || restaurantSlug.Contains('/') || restaurantSlug.Contains('\\') || restaurantSlug.Contains(".."))
                return null;

            foreach (var extension in Extensions)
            {
                var file = _environment.WebRootFileProvider.GetFileInfo("/img/restaurant/" + restaurantSlug + "-logo" + extension);
                if (!file.Exists)
                    continue;

                using var stream = file.CreateReadStream();
                using var memory = new MemoryStream();
                stream.CopyTo(memory);
                return memory.ToArray();
            }

            return null;
        }
    }
}
