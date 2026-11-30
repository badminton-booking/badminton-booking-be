using be_rallyhubv2.presentation.security;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace be_rallyhubv2.tests.integration.api;

public class AuthCookieServiceTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static string[] SetCookies(string environment)
    {
        var context = new DefaultHttpContext();
        new AuthCookieService(new Env(environment)).SetAuthCookies(
            context.Response, "access-value", TimeSpan.FromMinutes(15), "refresh-value", TimeSpan.FromDays(14));

        return context.Response.Headers.SetCookie.Select(c => c!.ToLowerInvariant()).ToArray();
    }

    [Fact]
    public void Cookies_are_http_only_same_site_lax_and_secure_in_production()
    {
        var cookies = SetCookies("Production");

        Assert.Equal(2, cookies.Length);
        Assert.All(cookies, c =>
        {
            Assert.Contains("httponly", c);
            Assert.Contains("samesite=lax", c);
            Assert.Contains("secure", c);
        });
    }

    [Fact]
    public void Cookies_are_not_marked_secure_in_development()
        => Assert.All(SetCookies("Development"), c => Assert.DoesNotContain("secure", c));

    [Fact]
    public void Refresh_cookie_is_limited_to_the_auth_path_and_lives_longer()
    {
        var cookies = SetCookies("Production");
        var access = cookies.Single(c => c.StartsWith("access_token="));
        var refresh = cookies.Single(c => c.StartsWith("refresh_token="));

        Assert.Contains("path=/;", access + ";");
        Assert.Contains("max-age=900", access);
        Assert.Contains("path=/api/v1/auth", refresh);
        Assert.Contains("max-age=1209600", refresh);
    }

    [Fact]
    public void Clearing_expires_both_cookies()
    {
        var context = new DefaultHttpContext();

        new AuthCookieService(new Env("Production")).ClearAuthCookies(context.Response);

        var cookies = context.Response.Headers.SetCookie.Select(c => c!.ToLowerInvariant()).ToArray();
        Assert.Equal(2, cookies.Length);
        Assert.All(cookies, c => Assert.Contains("expires=thu, 01 jan 1970", c));
    }
}