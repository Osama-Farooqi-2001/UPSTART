using Microsoft.AspNetCore.Authorization;

namespace Upstart.Authorization
{
    public class AnyRoleOrSuperAdminRequirement : IAuthorizationRequirement
    {
        public AnyRoleOrSuperAdminRequirement(params string[] roles) => Roles = roles;
        public IReadOnlyList<string> Roles { get; }
    }

    public class AnyRoleOrSuperAdminHandler : AuthorizationHandler<AnyRoleOrSuperAdminRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,AnyRoleOrSuperAdminRequirement requirement)
        {
            if (string.Equals(context.User.FindFirst("IsSuperAdmin")?.Value,"true",StringComparison.OrdinalIgnoreCase))
            {
                context.Succeed(requirement);
                return Task.CompletedTask;
            }

            if (requirement.Roles.Any(context.User.IsInRole))
            {
                context.Succeed(requirement);
            }
            {
                return Task.CompletedTask;
            }
        }
    }
}
