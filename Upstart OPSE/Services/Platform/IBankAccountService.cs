using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IBankAccountService
    {
        Task<BankAccountDto?> GetMyBankAccountAsync(string userId);

        Task<BankAccountDto> UpsertMyBankAccountAsync(string userId, BankAccountRequest request);
    }
}
