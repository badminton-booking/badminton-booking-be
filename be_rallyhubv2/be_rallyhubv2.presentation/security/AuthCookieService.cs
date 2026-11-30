using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.presentation.security;

public static class AuthCookieNames
{
    public const string AccessToken = "access_token";
    public const string RefreshToken = "refresh_token";

    public const string RefreshTokenPath = "/api/v1/auth";
}

public sealed class AuthCookieService(IHostEnvironment environment)
{
    public void SetAuthCookies(HttpResponse response, string accessToken, TimeSpan accessTokenLifeTime,
        string refreshToken, TimeSpan refreshTokenLifeTime)
    {
        response.Cookies.Append(AuthCookieNames.AccessToken, accessToken, Options("/", accessTokenLifeTime));
        response.Cookies.Append(AuthCookieNames.RefreshToken, refreshToken, Options(AuthCookieNames.RefreshTokenPath, refreshTokenLifeTime));
    }

    public void ClearAuthCookies(HttpResponse response)
    {
        response.Cookies.Delete(AuthCookieNames.AccessToken, Options("/", null));
        response.Cookies.Delete(AuthCookieNames.RefreshToken, Options(AuthCookieNames.RefreshTokenPath, null));
    }

    private CookieOptions Options(string path, TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = !environment.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = path,
        MaxAge = maxAge
    };
}