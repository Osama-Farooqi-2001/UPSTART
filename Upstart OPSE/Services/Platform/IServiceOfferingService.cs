using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IServiceOfferingService
    {
        Task<List<object>> GetMyOfferingsAsync(string userId);

        Task<object> CreateOrUpdateOfferingAsync(string userId, string role, CreateServiceOfferingRequest request);

        Task<List<object>> SyncMyPricingPackagesAsync(
            string userId,
            string role,
            IReadOnlyList<CreateServiceOfferingRequest> packages,
            bool savedAsDraft);

        Task ArchiveOfferingAsync(int offeringId, string actorUserId, bool isAdmin);

        Task<List<AdminServiceOfferingDto>> ListAdminOfferingsAsync();
    }
}
