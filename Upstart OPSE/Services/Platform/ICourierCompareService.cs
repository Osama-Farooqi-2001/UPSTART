using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface ICourierCompareService
    {
        Task<List<CourierCompareResultDto>> CompareAsync(string? fromCity, string? toCity, decimal? weightKg, bool sameDay);
    }
}
