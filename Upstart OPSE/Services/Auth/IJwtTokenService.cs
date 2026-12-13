namespace Upstart.Services.Auth
{
    public interface IJwtTokenService
    {
        Task<(string Token, DateTime Expiration)> CreateTokenAsync(ApplicationUser user,string role,bool isSuperAdmin,bool passwordSetupRequired = false);
    }
}
