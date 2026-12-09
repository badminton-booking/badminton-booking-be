using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.application.features.identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;

namespace be_rallyhubv2.presentation.security;

public sealed record PermissionRequirement(string Permission): IAuthorizationRequirement;

public sealed class PermissionAuthorizationHandler(IPermissionService permissions, ICurrentUser currentUser)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (currentUser.UserId is not { } userId)
            return;
        
        if(await permissions.HasPermissionAsync(userId, requirement.Permission, CancellationToken.None))
            context.Succeed(requirement);
    }
}

public static class PermissionEndpointExtensions
{
    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder: IEndpointConventionBuilder
        => builder.RequireAuthorization(policy => policy
                        .RequireAuthenticatedUser()
                        .AddRequirements(new PermissionRequirement(permission)));
}