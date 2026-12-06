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