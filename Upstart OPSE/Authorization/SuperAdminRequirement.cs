using Microsoft.AspNetCore.Authorization;

namespace Upstart.Authorization
{
    public class SuperAdminRequirement : IAuthorizationRequirement { }

    public class SuperAdminHandler : AuthorizationHandler<SuperAdminRequirement>
    {
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context,SuperAdminRequirement requirement)
        {
            if (string.Equals(context.User.FindFirst("IsSuperAdmin")?.Value,"true",StringComparison.OrdinalIgnoreCase))
            {
                context.Succeed(requirement);
            }
            return Task.CompletedTask;
        }
    }
}
