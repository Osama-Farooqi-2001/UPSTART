using System.Text.Json;

namespace Upstart.Entities.Providers
{
    public static class ProviderListingsJson
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false
        };

        public static List<ProviderListingItem> Parse(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<ProviderListingItem>();
            }

            try
            {
                return JsonSerializer.Deserialize<List<ProviderListingItem>>(json, Options)
                       ?? new List<ProviderListingItem>();
            }
            catch
            {
                return new List<ProviderListingItem>();
            }
        }

        public static string Serialize(IEnumerable<ProviderListingItem> items) =>
            JsonSerializer.Serialize(items ?? Array.Empty<ProviderListingItem>(), Options);
    }
}
