using Upstart.Models.Platform;
namespace Upstart.Services.Platform
{
    public interface IVerificationStatusService
    {
        string ResolveEffectiveStatus(bool isRejected, bool isVerified);
        Task<(bool IsRejected, bool IsVerified, string EffectiveStatus)> GetFlagsAsync(string userId);
        Task<string> GetEffectiveStatusAsync(string userId);
        Task<bool> IsEffectivelyVerifiedAsync(string userId);
        Task<object> GetVerificationStateAsync(string userId);
        Task<List<object>> GetRejectionHistoryAsync(string userId);
        Task<object> GetVerificationDocumentsAsync(string userId);
        Task<List<object>> ListByEffectiveStatusAsync(string effectiveStatus);
        /// <summary>Messaging / interaction safety check against the target user.</summary>
        Task<VerificationSafetyResult> EvaluateInteractionAsync(string targetUserId);
        /// <summary>Financial / booking safety check against the required counterparty.</summary>
        Task<VerificationSafetyResult> EvaluateTransactionAsync(string requiredUserId);
        /// <summary>Throws when the target is not effectively verified.</summary>
        Task EnsureVerifiedForInteractionAsync(string targetUserId);
        Task EnsureVerifiedForTransactionAsync(string requiredUserId);
    }
}
