namespace DineBook.Common.Extensions
{
    public static class LongExtensions
    {
        public static string ToDisplayFileSize(this long bytes)
        {
            if (bytes == 0)
            {
                return "0 KB";
            }

            if (bytes < 1024 * 1024)
            {
                return $"{bytes / 1024.0:0.#} KB";
            }
            else
            {
                return $"{bytes / (1024.0 * 1024.0):0.#} MB";
            }
        }
    }
}