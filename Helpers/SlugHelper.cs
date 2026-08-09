using System.Text.RegularExpressions;

namespace KeervaBotonics.API.Helpers
{
    public static class SlugHelper
    {
        public static string GenerateSlug(string text)
        {
            // Convert to lowercase
            string slug = text.ToLower();
            
            // Replace spaces with hyphens
            slug = Regex.Replace(slug, @"\s+", "-");
            
            // Remove any characters that are not alphanumeric or hyphens
            slug = Regex.Replace(slug, @"[^a-z0-9\-]", "");
            
            // Replace multiple hyphens with single hyphen
            slug = Regex.Replace(slug, @"\-+", "-");
            
            // Trim hyphens from start and end
            slug = slug.Trim('-');
            
            return slug;
        }
    }
}
