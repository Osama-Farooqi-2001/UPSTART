namespace Upstart.Helpers
{
    /// <summary>Turns relative /uploads paths into absolute URLs for API clients.</summary>
    public static class MediaUrlHelper
    {
        public static string? ToAbsolute(string? pathOrUrl, string? publicBaseUrl)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl))
            {
                return pathOrUrl;
            }

            var trimmed = pathOrUrl.Trim();
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            if (string.IsNullOrWhiteSpace(publicBaseUrl))
            {
                return trimmed;
            }

            var baseUrl = publicBaseUrl.Trim().TrimEnd('/');
            if (!trimmed.StartsWith('/'))
            {
                trimmed = "/" + trimmed;
            }

            return baseUrl + trimmed;
        }
    }
}
