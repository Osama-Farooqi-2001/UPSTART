using Upstart.Models.Auth;

namespace Upstart.Services.Auth
{
    public interface IUserRegistrationService
    {
        /// <summary>
        /// Self-signup insert. When <paramref name="sendWelcomeEmail"/> is false,
        /// caller will send OTP first and welcome mail after verify.
        /// </summary>
        Task<RegisterResult> RegisterAsync(RegisterModel model, bool sendWelcomeEmail = true);

        /// <summary>Admin creates an account — emails welcome + username + password.</summary>
        Task<RegisterResult> CreateByAdminAsync(AdminCreateUserRequest request, string? createdBy);

        /// <summary>Mark email confirmed after OTP verify (LINQ / Identity).</summary>
        Task ConfirmEmailAsync(string userId);

        /// <summary>Send the welcome credentials email after OTP verify.</summary>
        Task<bool> SendWelcomeCredentialsAsync(string email,string firstName,string role,string platformUserName,string plainPassword,bool createdByAdmin);
    }
}
