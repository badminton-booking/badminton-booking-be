using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.tests.integration.api;

public class AuthFlowTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    private static Task<HttpResponseMessage> GoogleAsync(HttpClient client, string subject, string email, bool verified = true)
        => client.PostAsJsonAsync("/api/v1/auth/google", new { idToken = $"{subject}|{email}|{verified}" });

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task<string?> CodeAsync(HttpResponseMessage response)
        => (await JsonAsync(response)).GetProperty("code").GetString();

    private static string CookieValue(HttpResponseMessage response, string name)
        => response.Headers.GetValues("Set-Cookie")
            .Single(c => c.StartsWith(name + "="))
            .Split(';')[0][(name.Length + 1)..];

    private HttpClient BareClient()
        => factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });

    // Trình duyệt luôn gửi Origin với request POST; HttpClient thì không, nên test phải tự thêm.
    private HttpClient BrowserClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        return client;
    }

    private static Task<HttpResponseMessage> RefreshWithAsync(HttpClient client, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", $"refresh_token={refreshToken}");
        request.Headers.Add("Origin", "http://localhost");
        return client.SendAsync(request);
    }

    [Fact]
    public async Task Admin_logs_in_with_http_only_cookies_and_no_token_in_the_body()
    {
        var response = await LoginAsync(factory.CreateClient(), AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookies = response.Headers.GetValues("Set-Cookie").Select(c => c.ToLowerInvariant()).ToArray();
        Assert.Equal(2, cookies.Length);
        Assert.All(cookies, c =>
        {
            Assert.Contains("httponly", c);
            Assert.Contains("samesite=lax", c);
        });

        var body = await JsonAsync(response);
        Assert.Equal(new[] { "ADMIN" }, body.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal(7, body.GetProperty("permissions").GetArrayLength());
        Assert.DoesNotContain("token", body.GetRawText(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Me_returns_the_signed_in_user()
    {
        var client = factory.CreateClient();
        await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        var response = await client.GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(AuthApiFactory.AdminEmail, (await JsonAsync(response)).GetProperty("email").GetString());
    }

    [Fact]
    public async Task Me_without_signing_in_is_unauthorized()
    {
        var response = await factory.CreateClient().GetAsync("/api/v1/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(AuthApiFactory.AdminEmail, "wrong-password")]
    [InlineData("nobody@example.com", "whatever-password")]
    public async Task Wrong_password_and_unknown_email_look_the_same(string email, string password)
    {
        var response = await LoginAsync(factory.CreateClient(), email, password);
        var problem = await JsonAsync(response);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Identity.InvalidCredentials", problem.GetProperty("code").GetString());
        Assert.Equal("Email hoặc mật khẩu không đúng.", problem.GetProperty("detail").GetString());
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Invalid_input_returns_422_with_translated_field_errors()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");

        var response = await LoginAsync(client, "", "");
        var problem = await JsonAsync(response);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal("Validation.Failed", problem.GetProperty("code").GetString());
        var errors = problem.GetProperty("errors").EnumerateArray().ToList();
        Assert.Contains(errors, e => e.GetProperty("field").GetString() == "email"
                                     && e.GetProperty("message").GetString() == "Email is required.");
        Assert.Contains(errors, e => e.GetProperty("field").GetString() == "password");
    }

    [Fact]
    public async Task Refresh_issues_a_new_pair_of_cookies()
    {
        var client = BareClient();
        var login = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var first = CookieValue(login, "refresh_token");

        var refreshed = await RefreshWithAsync(client, first);

        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.NotEqual(first, CookieValue(refreshed, "refresh_token"));
        Assert.NotEmpty(CookieValue(refreshed, "access_token"));
    }

    [Fact]
    public async Task Reusing_an_old_refresh_token_revokes_the_whole_chain()
    {
        var client = BareClient();
        var login = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var first = CookieValue(login, "refresh_token");
        var second = CookieValue(await RefreshWithAsync(client, first), "refresh_token");

        var reuse = await RefreshWithAsync(client, first);
        var afterReuse = await RefreshWithAsync(client, second);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal("Identity.InvalidRefreshToken", await CodeAsync(reuse));
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Refresh_works_through_the_browser_cookie_jar()
    {
        var client = BrowserClient();
        await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        var response = await client.PostAsync("/api/v1/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Logout_clears_cookies_and_revokes_the_refresh_token()
    {
        var client = BrowserClient();
        var login = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var refreshToken = CookieValue(login, "refresh_token");

        var logout = await client.PostAsync("/api/v1/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshWithAsync(BareClient(), refreshToken)).StatusCode);
    }

    [Fact]
    public async Task First_google_sign_in_registers_a_customer_and_the_second_reuses_it()
    {
        var email = NewEmail();
        var subject = Guid.NewGuid().ToString("N");

        var first = await JsonAsync(await GoogleAsync(factory.CreateClient(), subject, email));
        var second = await JsonAsync(await GoogleAsync(factory.CreateClient(), subject, email));

        Assert.Equal(new[] { "CUSTOMER" }, first.GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.Equal(4, first.GetProperty("permissions").GetArrayLength());
        Assert.Equal(first.GetProperty("id").GetGuid(), second.GetProperty("id").GetGuid());
        Assert.Equal(1, await factory.QueryAsync(db => db.Set<User>().CountAsync(u => u.Email == email)));
    }

    [Fact]
    public async Task Google_sign_in_links_to_an_existing_account_with_the_same_email()
    {
        var existing = await factory.AddUserAsync(NewEmail(), "Password-123456", UserStatus.Verified);

        var body = await JsonAsync(await GoogleAsync(factory.CreateClient(), Guid.NewGuid().ToString("N"), existing.Email));
        var passwordStillWorks = await LoginAsync(factory.CreateClient(), existing.Email, "Password-123456");

        Assert.Equal(existing.Id, body.GetProperty("id").GetGuid());
        Assert.Equal(HttpStatusCode.OK, passwordStillWorks.StatusCode);
    }

    [Fact]
    public async Task Linking_google_to_an_unverified_account_removes_the_old_password()
    {
        var existing = await factory.AddUserAsync(NewEmail(), "Attacker-password-1", UserStatus.NotVerified);

        var google = await GoogleAsync(factory.CreateClient(), Guid.NewGuid().ToString("N"), existing.Email);
        var oldPassword = await LoginAsync(factory.CreateClient(), existing.Email, "Attacker-password-1");

        Assert.Equal(HttpStatusCode.OK, google.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
    }

    [Fact]
    public async Task Unverified_google_email_is_forbidden()
    {
        var response = await GoogleAsync(factory.CreateClient(), "sub-x", NewEmail(), verified: false);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Identity.GoogleEmailNotVerified", await CodeAsync(response));
    }

    [Fact]
    public async Task Invalid_google_token_is_unauthorized()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/v1/auth/google", new { idToken = "bad" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Identity.InvalidGoogleToken", await CodeAsync(response));
    }

    [Theory]
    [InlineData(UserStatus.Banned, "Identity.AccountBanned")]
    [InlineData(UserStatus.NotVerified, "Identity.EmailNotVerified")]
    public async Task Banned_or_unverified_accounts_cannot_log_in(UserStatus status, string expectedCode)
    {
        var user = await factory.AddUserAsync(NewEmail(), "Password-123456", status);

        var response = await LoginAsync(factory.CreateClient(), user.Email, "Password-123456");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(expectedCode, await CodeAsync(response));
    }

    [Fact]
    public async Task Login_from_a_foreign_origin_is_blocked()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "https://evil.example");

        var response = await LoginAsync(client, AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Only_the_hash_of_the_refresh_token_is_stored()
    {
        var login = await LoginAsync(BareClient(), AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);
        var raw = Uri.UnescapeDataString(CookieValue(login, "refresh_token"));

        var stored = await factory.QueryAsync(db => db.Set<RefreshToken>().Select(t => t.TokenHash).ToListAsync());

        Assert.NotEmpty(stored);
        Assert.DoesNotContain(raw, stored);
        Assert.All(stored, hash => Assert.Matches("^[0-9a-f]{64}$", hash));
    }

    [Fact]
    public async Task Swagger_lists_the_auth_endpoints_and_the_google_test_page_is_served()
    {
        var client = factory.CreateClient();

        var swagger = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/v1/auth/login", swagger);
        Assert.Contains("/api/v1/auth/me", swagger);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/google-test.html")).StatusCode);
    }
}
