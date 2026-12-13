using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IProviderCatalogService
    {
        Task<ProviderDetailDto?> GetProviderDetailAsync(string userId, string? viewerUserId);

        Task<List<ProviderListingDto>> GetProviderListingsAsync(string userId);
    }
}
