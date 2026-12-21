using Carter;
using Microsoft.OpenApi.Models;
using Serilog;

namespace be_rallyhubv2.setup;

public static class ApiPipeline
{
    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        //đoạn 1: cbi thông tin cho request
        app.UseForwardedHeaders();//xử lý thông tin từ reverse Proxy
        app.UseMiddleware<CorrelationIdMiddleware>();
        //gắn mã ddeer truy vết request trong log
        app.UseMiddleware<SecurityHeadersMiddleware>();
        // đăng ksy các header sẽ được thêm khi response cbi gửi
        app.UseSerilogRequestLogging();//ghi log request

        //phải đứng trước exception handler để thông báo lỗi đúng ngôn ngữ của request
        //chuẩn bị cách trả response và lỗi
        app.UseRequestLocalization();//xác định ngôn ngữ
        app.UseExceptionHandler();//xử lý lỗi -> bao quanh các bước phía sau để xử lý khi có exception
        app.UseStatusCodePages();// xử lý lõi


        if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
            app.UseApiDocumentation();

        if (app.Environment.IsDevelopment())
        {
            app.UseStaticFiles();
        }
        else
        {
            app.UseHsts();// gửi header Strict-Transport-Security: dặn trình duyệt đợt sau tự dùng https
            app.UseHttpsRedirection();//redirect từ Http sang Https
        }
        //tìm endoint và ktra quyền truy cập
        app.UseRouting();//xác định được routing phù hợp
        app.UseCors();//kiểm soát cross-origin access
        app.UseRateLimiter();//giới hạn số lượng request
        app.UseMiddleware<OriginValidationMiddleware>();//kiểm tra origin
        app.UseAuthorization();//ktra quyền truy cập
//phân biệt được USE và MAP
//USE -> thêm vào pipeline
//MAP -> đăng ký

        app.MapCarter();//đăng ký các endpoint của carter
        //carter ở đây mang ý nghĩa gì ?
        //Carter : một thư viện hỗ trợ tổ chức Minimal APIs trong ASP.NET
        //theo tùng module, giúp tránh việc khai báo tất cả endpoint trực tiếp trong Programs
        app.MapApiHealthChecks();//đăng ksy health check endpoint

        return app;
    }
}