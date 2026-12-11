using Asp.Versioning;

namespace be_rallyhubv2.setup;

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
        services.AddSwaggerGen(options => options.CustomSchemaIds(SchemaId));
        
        return services;
    }

    public static string SchemaId(Type type)
    {
        var name = type.Name.Split('`')[0];
        
        return type.IsGenericType
            ? name + "Of" + string.Join("And", type.GetGenericArguments().Select(SchemaId))
            : name;
    }
    /*
     - Vấn đề Swagger: C# không có sẵn tên chữ đẹp cho kiểu generic
     PagedResult<PlatformConfigResponse> tự nó chỉ có tên kỹ thuật là PageResult1`.
     Swagger phải tự ghép tên, và nó ghép ngược:
     
     PlatformConfigResponsePagedResult     ← FE đọc: "cái gì đây?"  
     
     Cách giải: hàm SchemaId tự ghép tên theo đúng thứ tự đọc:
     
     PagedResult  +  "Of"  +  PlatformConfigResponse                                 
      → PagedResultOfPlatformConfigResponse     ← "trang kết quả của                  
      PlatformConfigResponse"
     */
    public static WebApplication UseApiDocumentation(this WebApplication app)
    {
        // Đăng nhập bằng enpoint login ngay trong Swagger: trình duyệt tự giữ cookie, không cần dán token
        app.UseSwagger();
        app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "RallyHub v1"));
        
        return app;
    }
}