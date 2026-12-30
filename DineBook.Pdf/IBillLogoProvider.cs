namespace DineBook.Pdf
{
    // Supplies a restaurant's logo image bytes (PNG or JPEG), or null when the restaurant has none
    public interface IBillLogoProvider
    {
        byte[] LogoFor(string restaurantSlug);
    }
}
