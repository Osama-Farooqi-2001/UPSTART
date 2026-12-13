using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities.Providers;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public class CourierCompareService : ICourierCompareService
    {
        private readonly AppDbContext _context;

        public CourierCompareService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<CourierCompareResultDto>> CompareAsync(
            string? fromCity,
            string? toCity,
            decimal? weightKg,
            bool sameDay)
        {
            var from = (fromCity ?? string.Empty).Trim();
            var to = (toCity ?? string.Empty).Trim();
            var weight = weightKg.GetValueOrDefault(0);

            var couriers = await _context.SetupCouriorMaster.AsNoTracking()
                .Where(c => c.IsActive && c.IsSearchable)
                .ToListAsync();

            // Prefer verified; if none, still show searchable actives for demo.
            var verified = couriers
                .Where(c => string.Equals(c.VerificationStatus, VerificationStatus.Verified, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (verified.Count > 0)
            {
                couriers = verified;
            }

            var results = new List<CourierCompareResultDto>();

            foreach (var c in couriers)
            {
                if (c.MaxWeightKg.HasValue && weight > 0 && weight > c.MaxWeightKg.Value)
                {
                    continue;
                }

                if (sameDay && !c.SameDayAvailable)
                {
                    continue;
                }

                var listings = ProviderListingsJson.Parse(c.ListingsJson)
                    .Where(l => l.IsActive)
                    .ToList();

                var minListingPrice = listings.Count > 0 ? listings.Min(l => l.BasePrice) : 0m;
                var rate = c.BaseDeliveryFee > 0 ? c.BaseDeliveryFee : minListingPrice;
                if (rate <= 0 && minListingPrice > 0)
                {
                    rate = minListingPrice;
                }

                var deliveryDays = sameDay && c.SameDayAvailable
                    ? 1
                    : listings
                        .Where(l => l.DeliveryDays > 0)
                        .Select(l => l.DeliveryDays)
                        .DefaultIfEmpty(3)
                        .Min();

                var coverageMatch = CityMatches(c, from) && CityMatches(c, to);
                var score = 0;
                if (coverageMatch) score += 100;
                if (sameDay && c.SameDayAvailable) score += 20;
                score += (int)Math.Round(c.AverageRating * 10);
                score += Math.Min(c.ReviewCount, 20);

                results.Add(new CourierCompareResultDto
                {
                    ProviderId = c.UserId,
                    Name = string.IsNullOrWhiteSpace(c.BusinessName) ? "Courier" : c.BusinessName,
                    Rate = rate,
                    DeliveryDays = deliveryDays,
                    SameDay = c.SameDayAvailable,
                    VehicleType = c.VehicleType,
                    AverageRating = c.AverageRating,
                    ReviewCount = c.ReviewCount,
                    CoverageMatch = coverageMatch,
                    RankScore = score,
                    City = c.City,
                    ProfileImageUrl = c.ProfileImageUrl
                });
            }

            return results
                .OrderByDescending(r => r.CoverageMatch)
                .ThenBy(r => r.Rate <= 0 ? decimal.MaxValue : r.Rate)
                .ThenBy(r => r.DeliveryDays)
                .ThenByDescending(r => r.AverageRating)
                .ThenByDescending(r => r.RankScore)
                .ToList();
        }

        private static bool CityMatches(SetupCouriorMaster courier, string city)
        {
            if (string.IsNullOrWhiteSpace(city))
            {
                return true;
            }

            var haystack = string.Join(" ", new[]
            {
                courier.CoverageCities,
                courier.CoverageAreas,
                courier.City,
                courier.SearchKeywords
            }.Where(s => !string.IsNullOrWhiteSpace(s)));

            return haystack.Contains(city, StringComparison.OrdinalIgnoreCase);
        }
    }
}
