using be_rallyhubv2.application.common;
using Microsoft.Extensions.Options;
using Serilog.Context;

namespace be_rallyhubv2.setup;

public sealed class CorrelationIdMiddleware(RequestDelegate next)
{  
    public const string HeaderName = "X-Correlation-ID";

    public async Task InvokeAsync(HttpContext context)
    {
        var incoming = context.Request.Headers[HeaderName].FirstOrDefault();//FE gửi thì dùng lại
        var correlationId = IsAcceptable(incoming) ? incoming! : Guid.NewGuid().ToString("N");//không có thì tự sinh ra để trace
        
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>//đặt header ngay trước khi gửi nên không bị exception handler xóa mất
        {
            context.Response.Headers[HeaderName] = correlationId;//trả về response
            return Task.CompletedTask;
        });

        using (LogContext.PushProperty("CorrelationId", correlationId))//gắn nó vào mọi log của request
        {
            await next.Invoke(context);
        }
    }

    //chỉ nhn id ngắn, ký tự an toàn: tránh người ngoài chèn rác vào log
    private static bool IsAcceptable(string? value)
        => !string.IsNullOrEmpty(value)
            && value.Length <= 64
            && value.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-') ;
}

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            return Task.CompletedTask;
        });
        
        return next(context);
    }
}
/*
 * - Phía trên là 3 header dặn trình duyệt cư xử an toàn hơn khi nhận response từ API
 * 1. X-Content-Type-Options: nosniff:  tin đúng content-type mà tôi đâ ghi, đừng tự đoán loại file
 *      chặn: kẻ xấu upload file ghi là ảnh nhwung bên trong là JS. Trình duyệt tự đoán theo nội thì thì có thể chạy script đó
 *
 * 2. X-Frame-Options: DENY: kông trang nào được nhúng tôi vào <iframe>
 *      không cho một trang ảo nào mà đè một cái button của mình "clickjacking"
 *
 * 3. Referrer-Policy: no-referrer: từ resposne này đi sang chỗ khác thì đừng nói mình đến từ đâu
 *      bình thường trình duyệt gửi URL trang trước trong header Referer. Nếu URL có dữ liệu nhạy cảm, ví
 *      /reset-password?token=abc123, trang bên ngoài sẽ nhận được token
 *
 */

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
