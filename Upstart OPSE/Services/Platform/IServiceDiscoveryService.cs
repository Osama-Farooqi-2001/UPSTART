using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IServiceDiscoveryService
    {
        Task<ServiceDiscoveryResultDto> DiscoverAsync(ServiceDiscoveryQuery query, CancellationToken cancellationToken = default);

        Task<ServiceCompareResultDto> CompareAsync(ComparePackagesRequest request, CancellationToken cancellationToken = default);

        Task<ServicePackageCardDto?> GetPackageAsync(string packageKey, CancellationToken cancellationToken = default);
    }
}
