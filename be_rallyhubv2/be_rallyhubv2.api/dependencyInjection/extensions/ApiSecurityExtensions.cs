using System.Threading.RateLimiting;
using be_rallyhubv2.application.abstractions;
using be_rallyhubv2.dependencyInjection.openapi;
using be_rallyhubv2.dependencyInjection.options;
using be_rallyhubv2.presentation.security;
using be_rallyhubv2.security;
using Carter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.dependencyInjection.extensions;

public static class ApiSecurityExtensions
{
    public static IServiceCollection AddApiSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CorsSettings>(configuration.GetSection(CorsSettings.SectionName));
        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));

        services.AddJwtCookieAuthentication();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
        services.AddSingleton<AuthCookieService>();
        
        services.AddCorsFromSettings();
        services.AddRateLimitingFromSetting();

        services.AddApiDocumentation();
        services.AddCarter();
        
        return services;
    }

    private static void AddCorsFromSettings(this IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IOptions<CorsSettings>>((cors, settings) =>
            cors.AddDefaultPolicy(policy => policy
                .WithOrigins(settings.Value.AllowedOrigins)   // không dùng "*" vì có gửi cookie
                .AllowCredentials()
                .AllowAnyHeader()
                .AllowAnyMethod()));
    }

    private static void AddRateLimitingFromSetting(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitSettings>>((limiter, settings) =>
        {
            var limits = settings.Value;

            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.GlobalLimiter =
                PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    PerMinute(ClientKey(context), limits.GlobalPerMinute));
            limiter.AddPolicy(RateLimitPolicies.Auth, context => PerMinute(ClientKey(context), limits.AuthPerMinute));
            limiter.AddPolicy(RateLimitPolicies.Webhook,
                context => PerMinute(ClientKey(context), limits.WebhookPerMinute));
        });
    }
    
    private static string ClientKey(HttpContext context)
        => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static RateLimitPartition<string> PerMinute(string key, int limit)
        => RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        });
}