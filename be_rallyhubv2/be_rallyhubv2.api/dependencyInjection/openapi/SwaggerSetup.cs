using Asp.Versioning;

namespace be_rallyhubv2.dependencyInjection.openapi;

public static class SwaggerSetup
{
    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1);
                options.AssumeDefaultVersionWhenUnspecified = true;//client không ghi phiên bản thì coi như là bản mặc định
                options.ReportApiVersions = true;//response c header api-supported-version: 1 để client biết đang có bản nào
            })
            .AddApiExplorer(options =>//bộ phận liệt kê các endpoint để swagger đọc
            {
                options.GroupNameFormat = "'v'V";//đặt tên nhóm : 'v' giữ nguyên, V là số chính -> v1, v2
                options.SubstituteApiVersionInUrl = true;//thay chỗ giữ trong URL bằng số thật
            });
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen();
        
        return services;
    }

    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        // Đăng nhập bằng enpoint login ngay trong Swagger: trình duyệt tự giữ cookie, không cần dán token
        app.UseSwagger();
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "RallyHub v1"));
        
        return app;
    }
}