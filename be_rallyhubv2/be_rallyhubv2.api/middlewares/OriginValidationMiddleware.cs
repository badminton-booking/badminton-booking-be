using be_rallyhubv2.contract.abstractions.common;
using be_rallyhubv2.dependencyInjection.options;
using be_rallyhubv2.presentation.abstractions;
using be_rallyhubv2.presentation.security;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.middlewares;

public sealed class OriginValidationMiddleware(RequestDelegate next, IOptions<CorsSettings> cors)
{
    private readonly HashSet<string> _allowOrigin = new(cors.Value.AllowedOrigins, StringComparer.OrdinalIgnoreCase);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!ChangesState(context.Request.Method) || IsTrusted(context.Request))
        {
            await next(context);
            return;
        }

        var problem = ApiProblem.FromError(context, CommonErrors.OriginNotAllowed);
        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }

    private static bool ChangesState(string method)
        => !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));

    private bool IsTrusted(HttpRequest request)
    {
        var origin = request.Headers.Origin.FirstOrDefault() ?? OriginOf(request.Headers.Referer.FirstOrDefault());

        if (origin is not null)
        {
            return _allowOrigin.Contains(origin) || string.Equals(origin, $"{request.Scheme}://{request.Host}", StringComparison.OrdinalIgnoreCase);
            
        }
        
        // Không có Origin (webhook, curl, server gọi server), ko cookie: chỉ cho qua nếu khong mang cookie đăng nhập
        return !request.Cookies.ContainsKey(AuthCookieNames.AccessToken)
            && !request.Cookies.ContainsKey(AuthCookieNames.RefreshToken);
    }
    
    private static string? OriginOf(string? referrer)
        => Uri.TryCreate(referrer, UriKind.Absolute, out var uri) ? uri.GetLeftPart(UriPartial.Authority) : null;
    //thử đọc chuỗi URL, sau đó lấy chuỗi bên trái từ giao thức, domain -> port
}