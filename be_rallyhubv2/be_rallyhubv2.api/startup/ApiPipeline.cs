using be_rallyhubv2.middlewares;
using Serilog;

namespace be_rallyhubv2.startup;

public static class ApiPipeline
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseForwardedHeaders();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseSerilogRequestLogging();
        
        //phải đứng trước exception handler để thông báo lỗi đúng ngôn ngữ của request
        app.UseRequestLocalization();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();// gửi header Strict-Transport-Security: dặn trình duyệt đợt sau tự dùng https
            app.UseHttpsRedirection();//redirect từ Http sang Https
        }
        
        app.UseRouting();
        app.MapApiHealthChecks();

        return app;
    }
}