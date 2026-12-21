using Upstart.Entities;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform
{
    public interface IProfileRequirementsService
    {
        /// <summary>True when the role must supply NTN for profile completion.</summary>
        bool RequiresNtn(string? role);

        /// <summary>True when Vendor must supply domain + service (category).</summary>
        bool RequiresVendorServiceFields(string? role);

        /// <summary>True when Admin / SuperAdmin skip the completion gate.</summary>
        bool SkipsProfileCompletion(string? role, bool isSuperAdmin);

        /// <summary>True when the role may manage bank account details (not Admin/Entrepreneur).</summary>
        bool AllowsBankDetails(string? role, bool isSuperAdmin = false);

        /// <summary>
        /// Legacy check. Marketing and Courier now collect a real CNIC, so this returns false.
        /// </summary>
        bool UsesPlaceholderCnic(string? role);

        ProfileRequirementsDto BuildRequirements(string? role, bool isSuperAdmin = false);

        ProfileRequirementsDto Evaluate(ApplicationUser user,UserProfile profile,string? role,bool isSuperAdmin = false);

        bool IsProfileComplete(ApplicationUser user,UserProfile profile,string? role,bool isSuperAdmin = false);
    }
}
