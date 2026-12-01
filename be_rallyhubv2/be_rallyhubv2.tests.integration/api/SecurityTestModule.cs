using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.domain.constants;
using be_rallyhubv2.presentation.security;
using Carter;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace be_rallyhubv2.tests.integration.api;

// Endpoint chỉ tồn tại trong test, để kiểm tra phần bảo mật khi chưa có tính năng thật.
internal sealed class SecurityTestModule : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        app.MapGet("/test/authenticated", (ICurrentUser user) => Results.Ok(new { user.UserId }))
            .RequireAuthorization();
        app.MapGet("/test/manage-facility", () => Results.Ok())
            .RequirePermission(PermissionCodes.FacilityManage);
        app.MapPost("/test/change", () => Results.Ok());
        app.MapPost("/test/limited", () => Results.Ok())
            .RequireRateLimiting(RateLimitPolicies.Auth);
    }
}