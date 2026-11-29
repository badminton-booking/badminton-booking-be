using Serilog.Context;

namespace be_rallyhubv2.middlewares;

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