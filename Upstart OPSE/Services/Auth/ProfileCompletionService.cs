using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Helpers;
using Upstart.Models.Platform;
using Upstart.Services.Platform;

namespace Upstart.Services.Auth
{
    public class ProfileCompletionService : IProfileCompletionService
    {
        private readonly AppDbContext _context;
        private readonly IRoleService _roleService;
        private readonly IProfileRequirementsService _profileRequirements;

        public ProfileCompletionService(AppDbContext context,IRoleService roleService,IProfileRequirementsService profileRequirements)
        {
            _context = context;
            _roleService = roleService;
            _profileRequirements = profileRequirements;
        }

        public async Task<bool> RequiresProfileCompletionAsync(string userId)
        {
            var status = await GetCompletionStatusAsync(userId);
            return !status.ProfileCompleted && !status.SkipsCompletion;
        }

        public async Task<ProfileRequirementsDto> GetCompletionStatusAsync(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new ProfileRequirementsDto
                {
                    ProfileCompleted = true,
                    SkipsCompletion = true
                };
            }

            var isSuperAdmin = await _roleService.IsSuperAdminAsync(userId);

            var role = await _roleService.GetUserRoleAsync(userId);

            if (string.IsNullOrWhiteSpace(role) && isSuperAdmin)
            {
                role = AppRoles.Admin;
            }

            if (_profileRequirements.SkipsProfileCompletion(role, isSuperAdmin))
            {
                return _profileRequirements.BuildRequirements(role, isSuperAdmin);
            }

            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
            {
                return _profileRequirements.BuildRequirements(role, isSuperAdmin);
            }

            var profile = await _context.UserProfiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId) ?? new Entities.UserProfile { UserId = userId };

            return _profileRequirements.Evaluate(user, profile, role, isSuperAdmin);
        }
    }
}
