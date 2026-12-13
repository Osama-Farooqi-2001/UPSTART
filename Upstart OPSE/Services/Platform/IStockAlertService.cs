using Upstart.Entities;

namespace Upstart.Services.Platform
{
    public interface IStockAlertService
    {
        Task EvaluateAfterStockChangeAsync(MarketplaceItem product, CancellationToken cancellationToken = default);
    }
}
