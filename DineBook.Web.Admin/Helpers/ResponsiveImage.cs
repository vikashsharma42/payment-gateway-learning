using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.FileProviders;

namespace DineBook.Web.Admin.Helpers
{
    // Renders a photo as a responsive image. A JPEG or PNG under /img/ is wrapped in a picture element with AVIF and
    // WebP sources when converted copies exist (see tools/optimize-images.sh). Other files, such as the SVG dish
    // artwork, are rendered as a plain img. Every image gets explicit width and height, so the layout is reserved
    // before the photo arrives.
    public sealed class ResponsiveImage
    {
        // Widths of the converted copies. A missing copy is skipped, so the list can grow without breaking pages.
        private static readonly int[] SizedWidths = { 400, 800 };
        private const string DefaultSizes = "(min-width: 768px) 210px, 45vw";

        // Which converted files exist. Read once per path and kept for the life of the process,
        // so run the conversion script before deploying.
        private static readonly ConcurrentDictionary<string, bool> KnownFiles = new(StringComparer.Ordinal);

        private readonly IFileProvider _webRoot;

        public ResponsiveImage(IWebHostEnvironment environment)
        {
            _webRoot = environment.WebRootFileProvider;
        }

        public IHtmlContent Render(string src, string alt, int width, int height, string cssClass = null,
            string fallback = null, bool eager = false, string sizes = null)
        {
            if (string.IsNullOrWhiteSpace(src))
            {
                src = fallback;
            }

            if (string.IsNullOrWhiteSpace(src))
            {
                return HtmlString.Empty;
            }

            // A sample drawing is swapped for its real photo. The drawing becomes the fallback.
            var photo = RealPhotos.Dish(src);
            if (!string.Equals(photo, src, StringComparison.Ordinal))
            {
                fallback = src;
                src = photo;
            }

            var encoder = HtmlEncoder.Default;
            var html = new StringBuilder();
            var convertible = IsConvertible(src);

            if (convertible)
            {
                var basePath = src.Substring(0, src.LastIndexOf('.'));
                var sizeList = sizes ?? DefaultSizes;
                html.Append("<picture>");
                AppendSource(html, basePath, "avif", "image/avif", sizeList);
                AppendSource(html, basePath, "webp", "image/webp", sizeList);
            }

            html.Append("<img src=\"").Append(encoder.Encode(src)).Append('"');
            html.Append(" alt=\"").Append(encoder.Encode(alt ?? string.Empty)).Append('"');
            if (!string.IsNullOrEmpty(cssClass))
            {
                html.Append(" class=\"").Append(encoder.Encode(cssClass)).Append('"');
            }
            html.Append(" width=\"").Append(width.ToString(CultureInfo.InvariantCulture)).Append('"');
            html.Append(" height=\"").Append(height.ToString(CultureInfo.InvariantCulture)).Append('"');
            html.Append(eager ? " loading=\"eager\" fetchpriority=\"high\"" : " loading=\"lazy\"");
            html.Append(" decoding=\"async\"");
            if (!string.IsNullOrEmpty(fallback))
            {
                html.Append(" data-fallback=\"").Append(encoder.Encode(fallback)).Append('"');
            }
            html.Append(" />");

            if (convertible)
            {
                html.Append("</picture>");
            }

            return new HtmlString(html.ToString());
        }

        private void AppendSource(StringBuilder html, string basePath, string extension, string mimeType, string sizes)
        {
            var candidates = new List<string>();
            foreach (var width in SizedWidths)
            {
                var widthText = width.ToString(CultureInfo.InvariantCulture);
                var file = basePath + "-" + widthText + "." + extension;
                if (FileExists(file))
                {
                    candidates.Add(file + " " + widthText + "w");
                }
            }

            if (candidates.Count == 0)
            {
                return;
            }

            var encoder = HtmlEncoder.Default;
            html.Append("<source type=\"").Append(mimeType).Append("\" srcset=\"")
                .Append(encoder.Encode(string.Join(", ", candidates)))
                .Append("\" sizes=\"").Append(encoder.Encode(sizes)).Append("\" />");
        }

        private bool FileExists(string path) =>
            KnownFiles.GetOrAdd(path, p => _webRoot.GetFileInfo(p).Exists);

        private static bool IsConvertible(string src) =>
            src.StartsWith("/img/", StringComparison.Ordinal)
            && (src.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                || src.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)
                || src.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
    }
}
