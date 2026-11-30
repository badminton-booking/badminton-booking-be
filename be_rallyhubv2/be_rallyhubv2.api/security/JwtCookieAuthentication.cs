using be_rallyhubv2.infrastructure.authentication;
using be_rallyhubv2.presentation.security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.security;

public static class JwtCookieAuthentication
{
    public static IServiceCollection AddJwtCookieAuthentication(this IServiceCollection services)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwt) =>
            {
                bearer.TokenValidationParameters = JwtValidation.CreateParameters(jwt.Value);
                bearer.Events = new JwtBearerEvents
                {
                    //token chỉ lấy trong cookie không lấy trong header
                    OnMessageReceived = context =>//mặc định thư viện tìm token trong header của Authorization
                    {
                        var token = context.Request.Cookies[AuthCookieNames.AccessToken];

                        if (string.IsNullOrEmpty(token))
                            context.NoResult();
                        else
                            context.Token = token;

                        return Task.CompletedTask;

                    }
                };
            });
        
        services.AddAuthorization();
        return services;
    }
}