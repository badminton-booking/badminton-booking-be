using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.Json;
using System.Threading.RateLimiting;
using be_rallyhubv2.application.common;
using Carter;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.setup;

public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddApiFoundation(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();

        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            var languages = new [] {new CultureInfo("vi"), new CultureInfo("en")};
            
            //Chỉ đổi ngôn ngữ giao diện(nếu có). Định dạng số/ngày luôn cố định (invariant).
           options.DefaultRequestCulture = new RequestCulture(CultureInfo.InvariantCulture, languages[0]);
           options.SupportedCultures = new[] { CultureInfo.InvariantCulture };
           options.SupportedUICultures =  languages;
           options.ApplyCurrentCultureToResponseHeaders = true;
        });

        services.AddProblemDetails(options => options.CustomizeProblemDetails = ProblemDetailsDefaults.Apply);
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.ConfigureHttpJsonOptions(options =>
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper)));
      
        services.AddOptions<ForwardedHeadersOptions>().Configure<IConfiguration>((options, configuration) =>
        {
             options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            //khi deploy Người dùng (IP 14.1.2.3, https) ──▶ Nginx ──▶ API (http)
            //cấu hình cái này lấy ip từ header của proxy và protocol để có thể chặn ip nếu người dùng spam
            if (configuration.GetValue<bool>("ReverseProxy:TrustForwardedHeaders"))//trường hợp nếu mình config là true, tức mình đứng sau 
            //proxy của render thì clear 2 cái trong if, để xóa bỏ cái quy luật tin để nó tin proxy của render
            {
                options.KnownNetworks.Clear();
                options.KnownProxies.Clear();
            }
            //đoạn trên chúng ta cấu hình cho app đọc được header của proxy rồi
            //nhưng vấn đề là ASP nó chỉ chấp nhận đọc header của những request mà nó tin, 
            //request mà nó tin là request đến từ chính máy đó, nhưng request của mình đã qua proxy của render rồi, vậy ần set up để tin
        });
        
        services.AddApiHealthChecks();
        
        return services;    
    }
}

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

public sealed class CorsSettings
{
    public const string SectionName = "Cors";
    
    public string[] AllowedOrigins { get; init; } = [];
}

public sealed class RateLimitSettings
{
    public const string SectionName = "RateLimiting";

    public int GlobalPerMinute { get; init; } = 100;
    public int AuthPerMinute { get; init; } = 5;
    public int WebhookPerMinute { get; init; } = 300;
}

public static class RateLimitPolicies
{
    public const string Auth = "auth";
    public const string Webhook = "webhook";
}
