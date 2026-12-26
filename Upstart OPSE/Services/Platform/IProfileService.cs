using Upstart.Models.Platform;
namespace Upstart.Services.Platform
{
    public interface IProfileService
    {
        Task<object> GetMyProfileAsync(string userId);
        Task<object> UpdateProfileAsync(string userId, UpdateProfileRequest request);
        Task<string> UploadProfileImageAsync(string userId, IFormFile file, IWebHostEnvironment env);
        Task RemoveProfileImageAsync(string userId);
        Task<string> UploadBannerImageAsync(string userId, IFormFile file, IWebHostEnvironment env);
        Task<string> UploadCnicAsync(string userId, IFormFile file, IWebHostEnvironment env, string side = "front");
        Task<string> UploadNtnDocumentAsync(string userId, IFormFile file, IWebHostEnvironment env);
        Task SubmitForVerificationAsync(string userId);
        Task<object?> GetPublicProfileAsync(string userId, string? viewerUserId = null);
        Task<IReadOnlyList<PublicPackageDto>> GetPublicPackagesAsync(string userIdOrName);
        Task<(Stream Stream, string ContentType, string FileName)?> OpenPrivateCnicAsync(string actorUserId,string ownerUserId,string side,IWebHostEnvironment env);
        Task<(Stream Stream, string ContentType, string FileName)?> OpenPrivateNtnAsync(string actorUserId, string ownerUserId, IWebHostEnvironment env);
        Task<ProfileRequirementsDto> GetProfileRequirementsAsync(string userId);
        Task<object> GetProfileCompletionStatusAsync(string userId);
        Task<object> GetAdminUserProfileAsync(string actorUserId, string targetUserId);
        Task<object> UpdateAdminUserProfileAsync(string actorUserId, string targetUserId, UpdateProfileRequest request);
        Task<List<object>> GetPendingVerificationsAsync();
        Task<List<object>> GetNonVerifiedUsersAsync();
        Task<List<object>> GetAllVerificationRecordsAsync();
        Task<List<object>> GetVerifiedUsersAsync();
        Task<List<object>> GetRejectedUsersAsync();
        Task<object> VerifyProfileAsync(string adminUserId, VerifyProfileRequest request);
    }
}
