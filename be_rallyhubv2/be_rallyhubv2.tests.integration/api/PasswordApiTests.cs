using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.enums;
using Microsoft.Net.Http.Headers;

namespace be_rallyhubv2.tests.integration.api;

public class PasswordApiTests(TimedRegisterApiFactory factory) : IClassFixture<TimedRegisterApiFactory>
{
    private const string Old = "caulong123";
    private const string New = "caulong456";
    private const string Auth = "/api/v1/auth/";

    private HttpClient BrowserClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        return client;
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private async Task<string> CreateUserAsync(UserStatus status = UserStatus.Verified)
    {
        var email = NewEmail();
        await factory.AddUserAsync(email, Old, status);
        return email;
    }

    private static Task<HttpResponseMessage> ForgotAsync(HttpClient client, string email)
        => client.PostAsJsonAsync(Auth + "forgot-password", new { email });

    private static Task<HttpResponseMessage> ResetAsync(HttpClient client, string email, string code,
        string newPassword = New)
        => client.PostAsJsonAsync(Auth + "reset-password", new { email, code, newPassword });

    private static async Task LoginAsync(HttpClient client, string email, string password,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        using var response = await client.PostAsJsonAsync(Auth + "login", new { email, password });
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task ProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, body.GetProperty("code").GetString());
    }

    private async Task<string> IssueAsync(HttpClient client, string email)
    {
        var before = factory.Emails.To(email).Count;
        using var response = await ForgotAsync(client, email);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var message = Assert.Single(factory.Emails.To(email).Skip(before));
        var code = CapturingEmailSender.CodeIn(message);
        Assert.Matches("^[0-9]{6}$", code);
        return code;
    }

    private static string Wrong(string code) => code == "000000" ? "000001" : "000000";

    private async Task<string> RegisterAsync(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync(Auth + "register",
            new { email, password = "binh1234", fullName = "An Nguyen" });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return CapturingEmailSender.CodeIn(Assert.Single(factory.Emails.To(email)));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T16")]
    public async Task Forgot_normalizes_email_and_sends_reset_instructions()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();

        using var response = await ForgotAsync(client, $" {email.ToUpperInvariant()} ");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var message = Assert.Single(factory.Emails.To(email));
        Assert.Matches("^[0-9]{6}$", CapturingEmailSender.CodeIn(message));
        Assert.Contains("15 phút", message.HtmlBody);
        Assert.Contains("bỏ qua", message.HtmlBody);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T17")]
    public async Task Reset_changes_password_and_clears_both_cookies()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(client, email, Old);
        var code = await IssueAsync(client, email);

        using var response = await ResetAsync(client, email, code);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await LoginAsync(client, email, New);
        await LoginAsync(client, email, Old, HttpStatusCode.Unauthorized);
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var values), "Reset must clear auth cookies");
        var cookies = SetCookieHeaderValue.ParseList(values.ToList());
        foreach (var name in new[] { "access_token", "refresh_token" })
        {
            var cookie = Assert.Single(cookies, c => c.Name.Value == name);
            Assert.True(cookie.Expires <= DateTimeOffset.UtcNow || cookie.MaxAge == TimeSpan.Zero);
        }
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T18")]
    public async Task Invalid_missing_and_banned_accounts_get_no_email()
    {
        using var client = BrowserClient();
        var banned = await CreateUserAsync(UserStatus.Banned);
        var before = factory.Emails.Count;

        await ProblemAsync(await ForgotAsync(client, "an@"), HttpStatusCode.UnprocessableEntity, "Validation.Failed");
        await ProblemAsync(await ForgotAsync(client, NewEmail()), HttpStatusCode.NotFound, "Identity.EmailNotRegistered");
        await ProblemAsync(await ForgotAsync(client, banned), HttpStatusCode.Forbidden, "Identity.AccountBanned");
        Assert.Equal(before, factory.Emails.Count);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T19")]
    public async Task Resend_obeys_cooldown_and_replaces_old_code()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var first = await IssueAsync(client, email);
        factory.Time.Advance(TimeSpan.FromSeconds(30));
        await ProblemAsync(await ForgotAsync(client, email), HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        factory.Time.Advance(TimeSpan.FromSeconds(31));
        var second = await IssueAsync(client, email);

        await ProblemAsync(await ResetAsync(client, email, first), HttpStatusCode.BadRequest, "Identity.ResetCodeInvalid");
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, second)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T20")]
    public async Task Verification_code_cannot_reset_password_and_remains_valid_for_verification()
    {
        using var client = BrowserClient();
        var email = NewEmail();
        var code = await RegisterAsync(client, email);
        await IssueAsync(client, email);

        await ProblemAsync(await ResetAsync(client, email, code), HttpStatusCode.BadRequest, "Identity.ResetCodeInvalid");
        using var verified = await client.PostAsJsonAsync(Auth + "verify-email", new { email, password = "binh1234", code });
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T21")]
    public async Task Mail_failure_still_consumes_cooldown()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        factory.Emails.Fail = true;
        try
        {
            Assert.Equal(HttpStatusCode.NoContent, (await ForgotAsync(client, email)).StatusCode);
            factory.Time.Advance(TimeSpan.FromSeconds(30));
            await ProblemAsync(await ForgotAsync(client, email), HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
            Assert.Empty(factory.Emails.To(email));
        }
        finally
        {
            factory.Emails.Fail = false;
        }
        factory.Time.Advance(TimeSpan.FromSeconds(30));
        await IssueAsync(client, email);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T22")]
    public async Task Five_wrong_attempts_cancel_code_until_reissued()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var code = await IssueAsync(client, email);
        for (var i = 0; i < 5; i++)
            await ProblemAsync(await ResetAsync(client, email, Wrong(code)), HttpStatusCode.BadRequest, "Identity.ResetCodeInvalid");

        await ProblemAsync(await ResetAsync(client, email, code), HttpStatusCode.BadRequest, "Identity.ResetCodeExpired");
        factory.Time.Advance(TimeSpan.FromSeconds(60));
        var replacement = await IssueAsync(client, email);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, replacement)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T23")]
    public async Task Expired_code_checks_value_first_and_preserves_password()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var code = await IssueAsync(client, email);
        factory.Time.Advance(TimeSpan.FromMinutes(16));

        await ProblemAsync(await ResetAsync(client, email, Wrong(code)), HttpStatusCode.BadRequest, "Identity.ResetCodeInvalid");
        await ProblemAsync(await ResetAsync(client, email, code), HttpStatusCode.BadRequest, "Identity.ResetCodeExpired");
        await LoginAsync(client, email, Old);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T24")]
    public async Task Reset_verifies_pending_account()
    {
        using var client = BrowserClient();
        var email = NewEmail();
        await RegisterAsync(client, email);
        var code = await IssueAsync(client, email);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, code)).StatusCode);
        await LoginAsync(client, email, New);
        await LoginAsync(client, email, "binh1234", HttpStatusCode.Unauthorized);
        using var resend = await client.PostAsJsonAsync(Auth + "resend-verification", new { email });
        await ProblemAsync(resend, HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T25")]
    public async Task Google_user_can_add_password_and_keep_google_login()
    {
        using var client = BrowserClient();
        var email = NewEmail();
        var google = new { idToken = $"sub-{email}|{email}|True" };
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Auth + "google", google)).StatusCode);
        var code = await IssueAsync(client, email);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, code, "caulong789")).StatusCode);
        await LoginAsync(client, email, "caulong789");
        Assert.Equal(HttpStatusCode.OK, (await client.PostAsJsonAsync(Auth + "google", google)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T26")]
    public async Task Reset_revokes_refresh_tokens_on_both_devices()
    {
        using var first = BrowserClient();
        using var second = BrowserClient();
        using var recovery = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(first, email, Old);
        await LoginAsync(second, email, Old);

        var code = await IssueAsync(recovery, email);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(recovery, email, code)).StatusCode);

        foreach (var device in new[] { first, second })
            Assert.Equal(HttpStatusCode.Unauthorized, (await device.PostAsync(Auth + "refresh", null)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T27")]
    public async Task Reset_allows_reusing_current_password()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var code = await IssueAsync(client, email);

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, code, Old)).StatusCode);
        await LoginAsync(client, email, Old);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T29")]
    public async Task Weak_passwords_do_not_consume_attempts()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var code = await IssueAsync(client, email);
        foreach (var password in new[] { "", "cau1", "12345678", "abcdefgh", new string('a', 128) + "1" })
        {
            using var response = await ResetAsync(client, email, code, password);
            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Identity.PasswordWeak", body.GetProperty("errors")[0].GetProperty("code").GetString());
        }

        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(client, email, code, "caulong1")).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T38")]
    public async Task Only_one_concurrent_reset_can_use_the_code()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        var code = await IssueAsync(client, email);
        var passwords = new[] { New, "caulong789" };

        var responses = await Task.WhenAll(passwords.Select(p => ResetAsync(client, email, code, p)));

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        var loser = Assert.Single(responses, r => r != winner);
        await ProblemAsync(loser, HttpStatusCode.BadRequest, "Identity.ResetCodeExpired");
        await LoginAsync(client, email, passwords[Array.IndexOf(responses, winner)]);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T39")]
    public async Task Concurrent_forgot_requests_send_only_one_email()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();

        var responses = await Task.WhenAll(ForgotAsync(client, email), ForgotAsync(client, email));

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        var loser = Assert.Single(responses, r => r != winner);
        await ProblemAsync(loser, HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        Assert.Single(factory.Emails.To(email));
    }
}
