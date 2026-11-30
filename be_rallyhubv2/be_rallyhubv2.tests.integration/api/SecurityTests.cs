using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.tests.integration.api;

public class SecurityTests(SecurityApiFactory factory) : IClassFixture<SecurityApiFactory>
{
    private static HttpRequestMessage Request(HttpMethod method, string path, string? accessToken = null, string? origin = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (accessToken is not null) request.Headers.Add("Cookie", $"access_token={accessToken}");
        if (origin is not null) request.Headers.Add("Origin", origin);
        return request;
    }

    private Task<HttpResponseMessage> SendAsync(HttpRequestMessage request)
        => factory.CreateBareClient().SendAsync(request);

    private static async Task<string?> CodeOfAsync(HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString();

    [Fact]
    public async Task Without_a_cookie_the_request_is_unauthorized()
    {
        var response = await SendAsync(Request(HttpMethod.Get, "/test/authenticated"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Auth.Unauthorized", await CodeOfAsync(response));
    }

    [Fact]
    public async Task A_garbage_token_is_unauthorized()
    {
        var response = await SendAsync(Request(HttpMethod.Get, "/test/authenticated", accessToken: "not-a-jwt"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_token_in_the_authorization_header_is_ignored()
    {
        var (_, token) = await factory.CreateUserAsync(RoleKey.Owner);
        var request = Request(HttpMethod.Get, "/test/authenticated");
        request.Headers.Add("Authorization", $"Bearer {token}");

        var response = await SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_valid_cookie_identifies_the_user()
    {
        var (userId, token) = await factory.CreateUserAsync(RoleKey.Customer);

        var response = await SendAsync(Request(HttpMethod.Get, "/test/authenticated", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(userId, body.GetProperty("userId").GetGuid());
    }

    [Fact]
    public async Task Missing_permission_is_forbidden()
    {
        var (_, token) = await factory.CreateUserAsync(RoleKey.Customer);

        var response = await SendAsync(Request(HttpMethod.Get, "/test/manage-facility", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Auth.Forbidden", await CodeOfAsync(response));
    }

    [Fact]
    public async Task Owner_has_the_facility_permission()
    {
        var (_, token) = await factory.CreateUserAsync(RoleKey.Owner);

        var response = await SendAsync(Request(HttpMethod.Get, "/test/manage-facility", token));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Banned_owner_loses_the_permission()
    {
        var (_, token) = await factory.CreateUserAsync(RoleKey.Owner, UserStatus.Banned);

        var response = await SendAsync(Request(HttpMethod.Get, "/test/manage-facility", token));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("https://evil.example", false, HttpStatusCode.Forbidden)]
    [InlineData("null", false, HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:3000", false, HttpStatusCode.OK)]   // origin được cấu hình
    [InlineData("http://localhost", false, HttpStatusCode.OK)]        // chính origin của API (Swagger)
    [InlineData(null, false, HttpStatusCode.OK)]                      // webhook/curl, không cookie
    [InlineData(null, true, HttpStatusCode.Forbidden)]                // có cookie nhưng không rõ nguồn
    public async Task State_changing_requests_are_checked_against_the_origin(
        string? origin, bool withCookie, HttpStatusCode expected)
    {
        var request = Request(HttpMethod.Post, "/test/change", withCookie ? "any-token" : null, origin);

        var response = await SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
            Assert.Equal("Common.OriginNotAllowed", await CodeOfAsync(response));
    }

    [Fact]
    public async Task Cors_preflight_allows_a_configured_origin_with_credentials()
    {
        var request = Request(HttpMethod.Options, "/test/change", origin: "http://localhost:3000");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await SendAsync(request);

        Assert.Equal("http://localhost:3000", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal("true", response.Headers.GetValues("Access-Control-Allow-Credentials").Single());
    }

    [Fact]
    public async Task Cors_preflight_does_not_allow_a_foreign_origin()
    {
        var request = Request(HttpMethod.Options, "/test/change", origin: "https://evil.example");
        request.Headers.Add("Access-Control-Request-Method", "POST");

        var response = await SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Swagger_document_is_available_in_development()
    {
        var response = await SendAsync(Request(HttpMethod.Get, "/swagger/v1/swagger.json"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

public sealed class LowLimitApiFactory : SecurityApiFactory
{
    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["RateLimiting:AuthPerMinute"] = "3";
        return settings;
    }
}

public class RateLimitTests(LowLimitApiFactory factory) : IClassFixture<LowLimitApiFactory>
{
    [Fact]
    public async Task Requests_over_the_limit_get_429_but_health_is_never_limited()
    {
        var client = factory.CreateBareClient();

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.PostAsync("/test/limited", null)).StatusCode);

        var rejected = await client.PostAsync("/test/limited", null);

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        var problem = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Common.RateLimited", problem.GetProperty("code").GetString());
        for (var i = 0; i < 20; i++)
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
    }
}