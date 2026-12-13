using QuestPDF.Drawing;
using QuestPDF.Infrastructure;
using System;
using System.IO;

namespace DineBook.Pdf
{
    // Sets up QuestPDF once: the license and the bill fonts (every *.ttf in the Fonts folder next to the app)
    internal static class BillFonts
    {
        public const string Family = "Inter";

        private static readonly object Gate = new object();
        private static bool _registered;

        public static void Register()
        {
            lock (Gate)
            {
                if (_registered)
                    return;

                _registered = true;
                QuestPDF.Settings.License = LicenseType.Community;

                var folder = Path.Combine(AppContext.BaseDirectory, "Fonts");
                if (!Directory.Exists(folder))
                    return;

                foreach (var file in Directory.GetFiles(folder, "*.ttf"))
                    FontManager.RegisterFont(new MemoryStream(File.ReadAllBytes(file)));
            }
        }
    }
}
