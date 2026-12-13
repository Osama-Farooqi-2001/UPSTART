using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public interface ILoginService
    {
        Task<AuthLoginResponse> LoginAsync(LoginModel model, string? ipAddress);
    }
}
