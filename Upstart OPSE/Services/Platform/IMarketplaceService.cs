using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IMarketplaceService
    {
        /// <summary>Public catalog — active products only (entrepreneur browse).</summary>
        Task<List<MarketplaceItemDto>> ListItemsAsync(string? search, string? sort, bool lowStockOnly = false);

        /// <summary>Public catalog with search, category filter, sorting and paging applied server side.</summary>
        Task<MarketplaceBrowseResultDto> BrowseAsync(MarketplaceBrowseQuery query);

        /// <summary>Categories that currently have published products, with counts.</summary>
        Task<List<MarketplaceCategoryDto>> GetCategoriesAsync();

        /// <summary>Vendor: own products. Admin: all products (including inactive).</summary>
        Task<List<MarketplaceItemDto>> ListManagedItemsAsync(string actorUserId,string? search,string? sort,bool lowStockOnly = false);

        Task<List<MarketplaceItemDto>> GetLowStockItemsAsync(string actorUserId);
        Task<List<RunningTotalRowDto>> GetRunningTotalsAsync(string actorUserId, int? productId = null, int take = 100);
        Task<MarketplaceItemDto> CreateItemAsync(string actorUserId, CreateMarketplaceItemRequest request);
        Task<MarketplaceItemDto> UpdateItemAsync(string actorUserId, int itemId, UpdateMarketplaceItemRequest request);
        Task<MarketplaceItemDto> AdjustStockAsync(string actorUserId, int itemId, AdjustInventoryRequest request);
        Task DeactivateItemAsync(string actorUserId, int itemId);
        Task<MarketplaceItemDto> AddImagesAsync(string actorUserId, int itemId, IFormFileCollection files, IWebHostEnvironment env);
        Task<MarketplaceItemDto?> GetByIdAsync(int id, string? actorUserId = null);
    }
}
