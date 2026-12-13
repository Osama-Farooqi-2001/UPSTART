using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IVendorProductService
    {
        Task<PagedResultDto<VendorProductDto>> ListAsync(string actorUserId, VendorProductListQuery query);
        Task<VendorProductDto?> GetAsync(string actorUserId, int productId, bool includeHistory = true);
        Task<VendorProductDto> CreateAsync(string actorUserId, UpsertVendorProductRequest request);
        Task<VendorProductDto> UpdateAsync(string actorUserId, int productId, UpsertVendorProductRequest request);
        Task<VendorProductDto> DuplicateAsync(string actorUserId, int productId);
        Task ArchiveAsync(string actorUserId, int productId);
        Task DeleteAsync(string actorUserId, int productId);
        Task<VendorProductDto> SubmitForApprovalAsync(string actorUserId, int productId);
        Task<VendorProductDto> PublishAsync(string actorUserId, int productId);
        Task ActivateAsync(string actorUserId, int productId, bool active);
        Task BulkSetActiveAsync(string actorUserId, IEnumerable<int> productIds, bool active);
        Task BulkArchiveAsync(string actorUserId, IEnumerable<int> productIds);

        Task<VendorProductDto> AddImagesAsync(string actorUserId, int productId, IFormFileCollection files, IWebHostEnvironment env);
        Task DeleteImageAsync(string actorUserId, int productId, int imageId);
        Task UpdateImageMetaAsync(string actorUserId, int productId, int imageId, UpdateImageMetaRequest request);
        Task ReorderImagesAsync(string actorUserId, int productId, ReorderImagesRequest request);

        Task<PagedResultDto<VendorProductDto>> ListInventoryAsync(string actorUserId, VendorProductListQuery query);
        Task<VendorProductDto> AdjustInventoryAsync(string actorUserId, TypedInventoryAdjustRequest request);
        Task<PagedResultDto<InventoryMovementDto>> ListMovementsAsync(string actorUserId, int? productId, int page, int pageSize);
        Task<List<VendorProductDto>> GetLowStockAsync(string actorUserId);

        Task<VendorDashboardSummaryDto> GetDashboardSummaryAsync(string actorUserId);
        Task<VendorDashboardActivityDto> GetDashboardActivityAsync(string actorUserId);

        Task<PagedResultDto<VendorProductDto>> ListPendingApprovalsAsync(int page, int pageSize, string? search);
        Task<VendorProductDto> ApproveAsync(string adminUserId, int productId, bool autoPublish = true);
        Task<VendorProductDto> RejectAsync(string adminUserId, int productId, string reason);

        Task<List<CategoryLookupDto>> GetCategoriesAsync();
        Task<List<BrandLookupDto>> GetBrandsAsync();

        Task<List<VendorProductVariantDto>> ListVariantsAsync(string actorUserId, int productId);
        Task<VendorProductVariantDto> UpsertVariantAsync(string actorUserId, int productId, VendorProductVariantInput input);
        Task DeleteVariantAsync(string actorUserId, int productId, int variantId);

        /// <summary>Wave 2: CSV export of managed products.</summary>
        Task<byte[]> ExportCsvAsync(string actorUserId, VendorProductListQuery query);

        /// <summary>Wave 2: best-sellers and status distribution for dashboard analytics.</summary>
        Task<VendorProductAnalyticsDto> GetAnalyticsAsync(string actorUserId);
    }
}
