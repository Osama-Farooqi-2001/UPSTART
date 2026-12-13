using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Services.Email;

namespace Upstart.Services.Platform
{
    public class StockAlertService : IStockAlertService
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _email;
        private readonly ILogger<StockAlertService> _logger;

        public StockAlertService(AppDbContext context,IEmailService email,ILogger<StockAlertService> logger)
        {
            _context = context;
            _email = email;
            _logger = logger;
        }

        public async Task EvaluateAfterStockChangeAsync(MarketplaceItem product, CancellationToken cancellationToken = default)
        {
            if (product == null || !product.ManageStock)
            {
                return;
            }

            // Fixed threshold default (10). Per-product StockThreshold wins when set > 0.
            var threshold = product.StockThreshold > 0
                ? product.StockThreshold
                : InventoryDefaults.LowStockThreshold;

            // Available = on-hand minus reserved holds.
            var available = Math.Max(0, product.CurrentQuantity - product.ReservedQuantity);
            // Low-stock band: 1..threshold inclusive. Zero is Out of Stock (still one alert cycle).
            var isAtOrBelowThreshold = available <= threshold;
            var state = await _context.StockAlertStates.FirstOrDefaultAsync(s => s.ProductId == product.Id, cancellationToken);

            if (isAtOrBelowThreshold)
            {
                // Once-per-cycle: no repeat emails while still low/out until restocked above threshold.
                if (state?.AlertActive == true)
                {
                    return;
                }

                if (state == null)
                {
                    state = new StockAlertState { ProductId = product.Id };
                    _context.StockAlertStates.Add(state);
                }

                state.AlertActive = true;
                state.LastAlertAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);

                var vendor = await _context.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == product.VendorId, cancellationToken);

                var vendorName = DisplayName(vendor);
                if (string.IsNullOrWhiteSpace(vendor?.Email))
                {
                    _logger.LogWarning(
                        "Low-stock alert for product {ProductId}: vendor {VendorId} has no email; still notifying admins.",
                        product.Id,
                        product.VendorId);
                }

                // Vendor + every platform admin (deduped). Placeholder domains are suppressed in EmailService.
                var recipientEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                if (!string.IsNullOrWhiteSpace(vendor?.Email))
                {
                    recipientEmails.Add(vendor.Email.Trim());
                }

                var adminUserIds = await _context.SetupPlatformMaster.AsNoTracking()
                    .Where(p => p.RoleName == AppRoles.Admin)
                    .Select(p => p.UserId)
                    .ToListAsync(cancellationToken);

                if (adminUserIds.Count > 0)
                {
                    var adminEmails = await _context.Users.AsNoTracking()
                        .Where(u => adminUserIds.Contains(u.Id) && u.Email != null && u.Email != "")
                        .Select(u => u.Email!)
                        .ToListAsync(cancellationToken);
                    foreach (var email in adminEmails)
                    {
                        recipientEmails.Add(email.Trim());
                    }
                }

                if (recipientEmails.Count == 0)
                {
                    _logger.LogWarning(
                        "Low-stock alert for product {ProductId} skipped: no vendor or admin email recipients.",
                        product.Id);
                    return;
                }

                foreach (var toEmail in recipientEmails)
                {
                    try
                    {
                        var isVendorRecipient = vendor?.Email != null
                            && string.Equals(toEmail, vendor.Email, StringComparison.OrdinalIgnoreCase);
                        await _email.SendLowStockAlertEmailAsync(
                            toEmail,
                            isVendorRecipient ? vendorName : "Admin",
                            product.Name,
                            available,
                            threshold,
                            isVendorRecipient ? null : vendorName);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(
                            ex,
                            "Failed low-stock email for product {ProductId} to {Email}",
                            product.Id,
                            toEmail);
                    }
                }

                return;
            }

            // Restocked above threshold → reset cycle so the next dip can email again.
            if (state is { AlertActive: true })
            {
                state.AlertActive = false;
                await _context.SaveChangesAsync(cancellationToken);
            }
        }

        private static string DisplayName(ApplicationUser? user)
        {
            if (user == null)
            {
                return "Vendor";
            }

            var name = string.Join(' ', new[] { user.FirstName, user.LastName }
                .Where(p => !string.IsNullOrWhiteSpace(p))).Trim();
            if (name.Length > 0)
            {
                return name;
            }

            return user.UserName ?? user.Email ?? "Vendor";
        }
    }
}
