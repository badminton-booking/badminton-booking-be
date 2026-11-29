using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using be_rallyhubv2.middlewares;
using be_rallyhubv2.startup;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Localization;

namespace be_rallyhubv2.dependencyInjection.openapi;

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

        services.Configure<ForwardedHeadersOptions>(options =>
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);
        //khi deploy Người dùng (IP 14.1.2.3, https) ──▶ Nginx ──▶ API (http)
        //cấu hình cái này lấy ip từ header của proxy và protocol để có thể chặn ip nếu người dùng spam
        
        services.AddApiHealthChecks();
        
        return services;    
    }
}