using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public interface ISignupOtpService
    {
        Task<StartSignupResult> StartSignupAsync(RegisterModel model, string? ipAddress);

        Task<StartSignupResult> ResendOtpAsync(string email, string? sessionId, string? ipAddress);

        Task<AuthLoginResponse> VerifyAndRegisterAsync(SignupVerifyRequest request, string? ipAddress);
    }
}
