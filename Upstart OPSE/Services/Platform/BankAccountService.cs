using Microsoft.EntityFrameworkCore;
using Upstart.Entities;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Auth;

namespace Upstart.Services.Platform
{
    public class BankAccountService : IBankAccountService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IProfileRequirementsService _profileRequirements;

        public BankAccountService(AppDbContext context,IRoleService roleService,IProfileRequirementsService profileRequirements)
        {
            _context = context;
            _roleService = roleService;
            _profileRequirements = profileRequirements;
        }

        public async Task<BankAccountDto?> GetMyBankAccountAsync(string userId)
        {
            await EnsureBankAccessAsync(userId);

            var row = await _context.ProviderPaymentDetails
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.UpdatedAt)
                .FirstOrDefaultAsync();

            return row == null ? null : Map(row);
        }

        public async Task<BankAccountDto> UpsertMyBankAccountAsync(string userId, BankAccountRequest request)
        {
            await EnsureBankAccessAsync(userId);

            if (request == null)
            {
                throw new InvalidOperationException("Bank account details are required.");
            }

            BankAccountValidator.EnsureValid(request.AccountTitle,request.BankName,request.AccountNumber,request.Iban);

            var title = request.AccountTitle.Trim();

            var bank = request.BankName.Trim();

            var accountNumber = BankAccountValidator.NormalizeAccountNumber(request.AccountNumber);

            var iban = BankAccountValidator.NormalizeIban(request.Iban);

            var row = await _context.ProviderPaymentDetails
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.UpdatedAt)
                .FirstOrDefaultAsync();

            if (row != null && row.IsLocked)
            {
                throw new InvalidOperationException("Bank details are locked and cannot be edited.");
            }

            if (row == null)
            {
                row = new ProviderPaymentDetails { UserId = userId };
                _context.ProviderPaymentDetails.Add(row);
            }

            row.AccountTitle = title;
            row.BankName = bank;
            row.AccountNumber = accountNumber;
            row.Iban = iban;
            row.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Lock after first successful complete save.
            if (!row.IsLocked)
            {
                row.IsLocked = true;
                row.LockedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            return Map(row);
        }

        private async Task EnsureBankAccessAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            var role = await _roleService.GetUserRoleAsync(userId);
            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);
            if (!_profileRequirements.AllowsBankDetails(role, isSuperAdmin))
            {
                throw new UnauthorizedAccessException(
                    "Bank account details are not available for your role.");
            }
        }

        private static BankAccountDto Map(ProviderPaymentDetails row) => new()
        {
            AccountTitle = row.AccountTitle ?? string.Empty,
            BankName = row.BankName ?? string.Empty,
            AccountNumber = row.AccountNumber ?? string.Empty,
            Iban = row.Iban ?? string.Empty,
            UpdatedAt = row.UpdatedAt,
            IsLocked = row.IsLocked,
            LockedAt = row.LockedAt
        };
    }
}
