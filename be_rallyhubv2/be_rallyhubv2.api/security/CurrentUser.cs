using System.Security.Claims;
using be_rallyhubv2.application.abstractions;

namespace be_rallyhubv2.security;

public sealed class CurrentUser(IHttpContextAccessor accessor): ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public Guid? UserId
        => Guid.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
}