using Upstart.Models.Platform;

namespace Upstart.Services.Auth
{
    public interface IProfileCompletionService
    {
        Task<bool> RequiresProfileCompletionAsync(string userId);

        Task<ProfileRequirementsDto> GetCompletionStatusAsync(string userId);
    }
}
