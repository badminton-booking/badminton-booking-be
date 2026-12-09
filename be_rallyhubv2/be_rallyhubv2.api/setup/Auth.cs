using System.Security.Claims;
using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.setup;

public static class JwtCookieAuthentication
{
    public static IServiceCollection AddJwtCookieAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.TokenValidationParameters = JwtValidation.CreateParameters(jwt.Value);
                bearer.Events = new JwtBearerEvents
                {
                    //token chỉ lấy trong cookie không lấy trong header
                    OnMessageReceived = context =>//mặc định thư viện tìm token trong header của Authorization
                    {
                        var token = context.Request.Cookies[AuthCookieNames.AccessToken];

                        if (string.IsNullOrEmpty(token))
                            context.NoResult();
                        else
                            context.Token = token;

                        return Task.CompletedTask;

                    }
                };
            });
        
        services.AddAuthorization();
        return services;
    }
}

public static class AuthCookieNames
{
    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";

    public const string RefreshTokenPath = "/api/v1/auth";
}

public sealed class AuthCookieService(IHostEnvironment environment)
{
    public void SetAuthCookies(HttpResponse response, string accessToken, TimeSpan accessTokenLifeTime,
        string refreshToken, TimeSpan refreshTokenLifeTime)
    {
        response.Cookies.Append(AuthCookieNames.AccessToken, accessToken, Options("/", accessTokenLifeTime));
        response.Cookies.Append(AuthCookieNames.RefreshToken, refreshToken, Options(AuthCookieNames.RefreshTokenPath, refreshTokenLifeTime));
    }

    public void ClearAuthCookies(HttpResponse response)
    {
        response.Cookies.Delete(AuthCookieNames.AccessToken, Options("/", null));
        response.Cookies.Delete(AuthCookieNames.RefreshToken, Options(AuthCookieNames.RefreshTokenPath, null));
    }

    private CookieOptions Options(string path, TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = path,
        MaxAge = maxAge
    };
}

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

public sealed class CurrentUser(IHttpContextAccessor accessor): ICurrentUser
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public Guid? UserId
        => Guid.TryParse(User?.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
}
