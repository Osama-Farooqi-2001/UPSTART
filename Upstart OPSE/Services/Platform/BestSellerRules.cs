using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Marketplace rule: each vendor may appoint at most 3 Best Seller products,
    /// and may make at most 3 new appointments in any rolling 7-day window.
    /// </summary>
    public static class BestSellerRules
    {
        public const int MaxActiveBestSellersPerVendor = 3;
        public const int MaxAppointmentsPerWeek = 3;
        public static readonly TimeSpan AppointmentWindow = TimeSpan.FromDays(7);

        public static async Task ApplyAppointmentAsync(
            AppDbContext context,
            MarketplaceItem item,
            bool wantBestSeller,
            CancellationToken cancellationToken = default)
        {
            if (item.VendorId is null || string.IsNullOrWhiteSpace(item.VendorId))
            {
                throw new InvalidOperationException("Product vendor is required before appointing a Best Seller.");
            }

            var wasBestSeller = item.IsBestSeller;

            if (!wantBestSeller)
            {
                item.IsBestSeller = false;
                // Keep BestSellerSetAt so weekly appointment quota still counts.
                return;
            }

            if (wasBestSeller)
            {
                item.IsBestSeller = true;
                item.BestSellerSetAt ??= DateTime.UtcNow;
                return;
            }

            var vendorId = item.VendorId;
            var excludeId = item.Id;

            var activeCount = await context.MarketplaceItems
                .AsNoTracking()
                .CountAsync(
                    i => i.VendorId == vendorId
                         && i.IsBestSeller
                         && i.Status != ProductStatuses.Deleted
                         && i.Id != excludeId,
                    cancellationToken);

            if (activeCount >= MaxActiveBestSellersPerVendor)
            {
                throw new InvalidOperationException(
                    $"You can mark at most {MaxActiveBestSellersPerVendor} products as Best Seller. Unmark another product first.");
            }

            var weekStart = DateTime.UtcNow.Subtract(AppointmentWindow);
            var appointmentsThisWeek = await context.MarketplaceItems
                .AsNoTracking()
                .CountAsync(
                    i => i.VendorId == vendorId
                         && i.Status != ProductStatuses.Deleted
                         && i.BestSellerSetAt != null
                         && i.BestSellerSetAt >= weekStart
                         && i.Id != excludeId,
                    cancellationToken);

            if (appointmentsThisWeek >= MaxAppointmentsPerWeek)
            {
                throw new InvalidOperationException(
                    $"You can appoint at most {MaxAppointmentsPerWeek} Best Seller products per week. Try again after your earlier appointments age out of the 7-day window.");
            }

            item.IsBestSeller = true;
            item.BestSellerSetAt = DateTime.UtcNow;
        }
    }
}
