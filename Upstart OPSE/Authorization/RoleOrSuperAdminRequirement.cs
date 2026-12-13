using Microsoft.AspNetCore.Authorization;

namespace Upstart.Authorization
{
    public class RoleOrSuperAdminRequirement : IAuthorizationRequirement
    {
        public RoleOrSuperAdminRequirement(string role) => Role = role;
        public string Role { get; }
    }

    public class RoleOrSuperAdminHandler : AuthorizationHandler<RoleOrSuperAdminRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,RoleOrSuperAdminRequirement requirement)
        {
            var isSuperAdmin = string.Equals(context.User.FindFirst("IsSuperAdmin")?.Value,"true",StringComparison.OrdinalIgnoreCase);

            if (isSuperAdmin)
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            if (context.User.IsInRole(requirement.Role))
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }
}
