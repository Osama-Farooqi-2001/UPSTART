using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Upstart.Services.Auth
{
    public class JwtTokenService : IJwtTokenService
    {
        private const int NormalTokenLifetimeHours = 8;
        private const int SetupTokenLifetimeMinutes = 30;

        public const string PasswordSetupRequiredClaim = "PasswordSetupRequired";

        private readonly IConfiguration _configuration;

        public JwtTokenService(IConfiguration configuration) => _configuration = configuration;

        public Task<(string Token, DateTime Expiration)> CreateTokenAsync(ApplicationUser user,string role,bool isSuperAdmin,bool passwordSetupRequired = false)
        {
            var signingKey = _configuration["Jwt:Key"];
            if (string.IsNullOrWhiteSpace(signingKey))
            {
                throw new InvalidOperationException("Jwt:Key is not configured.");
            }

            var expiration = passwordSetupRequired ? DateTime.UtcNow.AddMinutes(SetupTokenLifetimeMinutes): DateTime.UtcNow.AddHours(NormalTokenLifetimeHours);

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new("IsSuperAdmin", isSuperAdmin ? "true" : "false"),
                new(PasswordSetupRequiredClaim, passwordSetupRequired ? "true" : "false"),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N"))
            };

            if (!string.IsNullOrWhiteSpace(role))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            if (passwordSetupRequired)
            {
                claims.Add(new Claim(PasswordResetService.MustChangePasswordClaim, "true"));
            }

            var credentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiration,
                signingCredentials: credentials
            );

            var encoded = new JwtSecurityTokenHandler().WriteToken(token);

            return Task.FromResult<(string Token, DateTime Expiration)>((encoded, expiration));
        }
    }
}
