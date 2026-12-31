using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Net.Http.Headers;

namespace be_rallyhubv2.tests.integration.api;

public class PasswordApiTests(TimedRegisterApiFactory factory) : IClassFixture<TimedRegisterApiFactory>, IDisposable
{
    // Các ca OTP tua giờ trên fixture dùng chung. JWT của ca sau phải có hiệu lực ngay.
    private readonly DateTimeOffset _start = factory.Time.GetUtcNow();

    public void Dispose() => factory.Time.Advance(_start - factory.Time.GetUtcNow());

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

    private static Task<HttpResponseMessage> ChangeAsync(HttpClient client, string currentPassword = Old,
        string newPassword = New)
        => client.PostAsJsonAsync(Auth + "change-password", new { currentPassword, newPassword });

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T28")]
    public async Task Ban_after_login_and_code_issue_blocks_both_password_operations()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(client, email, Old);
        var code = await IssueAsync(client, email);
        await factory.QueryAsync(db => db.Users.Where(u => u.Email == email)
            .ExecuteUpdateAsync(update => update.SetProperty(u => u.Status, UserStatus.Banned)));

        await ProblemAsync(await ResetAsync(client, email, code), HttpStatusCode.Forbidden, "Identity.AccountBanned");
        await ProblemAsync(await ChangeAsync(client), HttpStatusCode.Forbidden, "Identity.AccountBanned");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T30")]
    public async Task Successful_change_only_accepts_new_password()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(client, email, Old);

        using var response = await ChangeAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        await LoginAsync(client, email, New);
        await LoginAsync(client, email, Old, HttpStatusCode.Unauthorized);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T31")]
    public async Task Change_requires_login_and_valid_passwords()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        await ProblemAsync(await ChangeAsync(client), HttpStatusCode.Unauthorized, "Auth.Unauthorized");
        await LoginAsync(client, email, Old);

        using var missing = await client.PostAsJsonAsync(Auth + "change-password", new { newPassword = New });
        await ProblemAsync(missing, HttpStatusCode.UnprocessableEntity, "Validation.Failed");
        await ProblemAsync(await ChangeAsync(client, "wrong123"), HttpStatusCode.BadRequest, "Identity.CurrentPasswordWrong");
        await ProblemAsync(await ChangeAsync(client, Old, "cau1"), HttpStatusCode.UnprocessableEntity, "Validation.Failed");
        await LoginAsync(client, email, Old);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T32")]
    public async Task Google_only_user_cannot_change_password()
    {
        using var client = BrowserClient();
        var email = NewEmail();
        using var google = await client.PostAsJsonAsync(Auth + "google", new { idToken = $"sub-{email}|{email}|True" });
        Assert.Equal(HttpStatusCode.OK, google.StatusCode);

        await ProblemAsync(await ChangeAsync(client), HttpStatusCode.Conflict, "Identity.PasswordNotSet");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T33")]
    public async Task Current_password_is_verified_before_rejecting_reuse()
    {
        using var client = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(client, email, Old);

        await ProblemAsync(await ChangeAsync(client, Old, Old), HttpStatusCode.BadRequest, "Identity.PasswordUnchanged");
        await ProblemAsync(await ChangeAsync(client, New, New), HttpStatusCode.BadRequest, "Identity.CurrentPasswordWrong");
        await LoginAsync(client, email, Old);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T34")]
    public async Task Only_device_that_changed_password_can_refresh()
    {
        using var first = BrowserClient();
        using var second = BrowserClient();
        var email = await CreateUserAsync();
        await LoginAsync(first, email, Old);
        await LoginAsync(second, email, Old);

        Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(first)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await first.PostAsync(Auth + "refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.PostAsync(Auth + "refresh", null)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T35")]
    public async Task Redis_outage_blocks_recovery_but_allows_change()
    {
        // Dùng Redis riêng để không làm ảnh hưởng các ca khác.
        var api = new RegisterApiFactory();
        await api.InitializeAsync();
        try
        {
            using var client = api.CreateClient();
            client.DefaultRequestHeaders.Add("Origin", "http://localhost");
            var email = NewEmail();
            await api.AddUserAsync(email, Old, UserStatus.Verified);
            await LoginAsync(client, email, Old);
            await api.PauseRedisAsync();
            try
            {
                await ProblemAsync(await ForgotAsync(client, email), HttpStatusCode.InternalServerError, "Common.Unexpected");
                await ProblemAsync(await ForgotAsync(client, NewEmail()), HttpStatusCode.InternalServerError, "Common.Unexpected");
                await ProblemAsync(await ResetAsync(client, email, "123456"), HttpStatusCode.InternalServerError, "Common.Unexpected");
                Assert.Equal(HttpStatusCode.NoContent, (await ChangeAsync(client)).StatusCode);
                Assert.Equal(0, api.Emails.Count);
            }
            finally
            {
                await api.UnpauseRedisAsync();
            }
        }
        finally
        {
            await ((IAsyncLifetime)api).DisposeAsync();
        }
    }

    private sealed class PasswordRateLimitFactory : RegisterApiFactory
    {
        protected override Dictionary<string, string> Settings()
        {
            var settings = base.Settings();
            settings["RateLimiting:AuthPerMinute"] = "5";
            return settings;
        }
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T36")]
    [InlineData("forgot-password", HttpStatusCode.NotFound, "Identity.EmailNotRegistered")]
    [InlineData("reset-password", HttpStatusCode.BadRequest, "Identity.ResetCodeInvalid")]
    [InlineData("change-password", HttpStatusCode.BadRequest, "Identity.CurrentPasswordWrong")]
    public async Task Sixth_request_is_rate_limited(string route, HttpStatusCode status, string error)
    {
        var api = new PasswordRateLimitFactory();
        await api.InitializeAsync();
        try
        {
            using var client = api.CreateClient();
            client.DefaultRequestHeaders.Add("Origin", "http://localhost");
            var email = NewEmail();
            if (route == "change-password")
            {
                var user = await api.AddUserAsync(email, Old, UserStatus.Verified);
                await using var scope = api.Services.CreateAsyncScope();
                var tokens = scope.ServiceProvider.GetRequiredService<ITokenService>();
                var access = tokens.CreateAccessToken(user.Id, new[] { "CUSTOMER" });
                client.DefaultRequestHeaders.Add("Cookie", $"access_token={access}");
            }

            Task<HttpResponseMessage> SendAsync() => route switch
            {
                "forgot-password" => ForgotAsync(client, email),
                "reset-password" => ResetAsync(client, email, "123456"),
                "change-password" => ChangeAsync(client, "wrong123"),
                _ => throw new ArgumentOutOfRangeException(nameof(route))
            };

            for (var i = 0; i < 5; i++)
                await ProblemAsync(await SendAsync(), status, error);

            await ProblemAsync(await SendAsync(), HttpStatusCode.TooManyRequests, "Common.RateLimited");
        }
        finally
        {
            await ((IAsyncLifetime)api).DisposeAsync();
        }
    }

    // Mỗi lần kiểm tra dùng kết nối khác để thấy các request đang chờ khóa thật trong PostgreSQL.
    private async Task WaitForUserLocksAsync(params Task<HttpResponseMessage>[] requests)
    {
        for (var i = 0; i < 100; i++)
        {
            var waiting = await factory.QueryAsync(db => db.Database.SqlQueryRaw<int>("""
                SELECT count(*)::int AS "Value" FROM pg_stat_activity
                WHERE datname = current_database() AND wait_event_type = 'Lock'
                  AND query ILIKE '%FOR NO KEY UPDATE%'
                """).SingleAsync());
            Assert.All(requests, request => Assert.False(request.IsCompleted));
            if (waiting >= requests.Length)
                return;
            await Task.Delay(50);
        }

        Assert.Fail("Không thấy đủ request chờ khóa dòng user trong PostgreSQL.");
    }

    private static async Task<AppDbContext> LockUserAsync(IServiceProvider services, Guid userId)
    {
        var db = services.GetRequiredService<AppDbContext>();
        await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE id = {userId} FOR NO KEY UPDATE");
        return db;
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T37")]
    public async Task Concurrent_changes_only_accept_one_new_password()
    {
        using var client = BrowserClient();
        var user = await factory.AddUserAsync(NewEmail(), Old, UserStatus.Verified);
        await LoginAsync(client, user.Email, Old);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = await LockUserAsync(scope.ServiceProvider, user.Id);
        var passwords = new[] { New, "caulong789" };

        var requests = passwords.Select(p => ChangeAsync(client, Old, p)).ToArray();
        await WaitForUserLocksAsync(requests);
        await db.Database.CommitTransactionAsync();

        var responses = await Task.WhenAll(requests);
        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.NoContent);
        await ProblemAsync(Assert.Single(responses, r => r != winner), HttpStatusCode.BadRequest, "Identity.CurrentPasswordWrong");
        await LoginAsync(client, user.Email, passwords[Array.IndexOf(responses, winner)]);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T40")]
    public async Task Refresh_waits_for_user_lock_and_observes_revocation()
    {
        using var client = BrowserClient();
        var user = await factory.AddUserAsync(NewEmail(), Old, UserStatus.Verified);
        await LoginAsync(client, user.Email, Old);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = await LockUserAsync(scope.ServiceProvider, user.Id);

        var refresh = client.PostAsync(Auth + "refresh", null);
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.False(refresh.IsCompleted);
        await WaitForUserLocksAsync(refresh);
        var now = factory.Time.GetUtcNow();
        var rows = await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(t => t.RevokedAt, now));
        Assert.Equal(1, rows);
        await db.Database.CommitTransactionAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await refresh).StatusCode);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T41")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Password_update_revokes_token_committed_by_concurrent_refresh(bool reset)
    {
        using var client = BrowserClient();
        var user = await factory.AddUserAsync(NewEmail(), Old, UserStatus.Verified);
        await LoginAsync(client, user.Email, Old);
        var code = reset ? await IssueAsync(client, user.Email) : null;
        await using var scope = factory.Services.CreateAsyncScope();
        var db = await LockUserAsync(scope.ServiceProvider, user.Id);
        var token = new RefreshToken
        {
            UserId = user.Id,
            FamilyId = Guid.NewGuid(),
            TokenHash = Guid.NewGuid().ToString("N"),
            ExpiresAt = factory.Time.GetUtcNow().AddDays(1)
        };
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();

        var update = reset ? ResetAsync(client, user.Email, code!) : ChangeAsync(client);
        await WaitForUserLocksAsync(update);
        await db.Database.CommitTransactionAsync();

        Assert.Equal(HttpStatusCode.NoContent, (await update).StatusCode);
        var stored = await factory.QueryAsync(context => context.RefreshTokens.SingleAsync(t => t.Id == token.Id));
        Assert.NotNull(stored.RevokedAt);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T42")]
    public async Task Old_password_login_waits_and_cannot_create_session()
    {
        await CheckConcurrentLoginAsync(false);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T43")]
    public async Task Google_login_preserves_password_set_by_concurrent_reset()
    {
        await CheckConcurrentLoginAsync(true);
    }

    private async Task CheckConcurrentLoginAsync(bool google)
    {
        using var client = BrowserClient();
        var email = NewEmail();
        var user = await factory.AddUserAsync(email, Old, google ? UserStatus.NotVerified : UserStatus.Verified);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = await LockUserAsync(scope.ServiceProvider, user.Id);
        var hash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().Hash(New);
        var locked = await db.Users.SingleAsync(u => u.Id == user.Id);
        locked.PasswordHash = hash;
        locked.Status = UserStatus.Verified;
        locked.EmailVerifiedAt = factory.Time.GetUtcNow();
        await db.SaveChangesAsync();

        var login = google
            ? client.PostAsJsonAsync(Auth + "google", new { idToken = $"sub-{email}|{email}|True" })
            : client.PostAsJsonAsync(Auth + "login", new { email, password = Old });
        await WaitForUserLocksAsync(login);
        await db.Database.CommitTransactionAsync();

        using var response = await login;
        if (google)
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var stored = await factory.QueryAsync(context => context.Users.SingleAsync(u => u.Id == user.Id));
            Assert.Equal(hash, stored.PasswordHash);
        }
        else
        {
            await ProblemAsync(response, HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");
            Assert.False(await factory.QueryAsync(context => context.RefreshTokens.AnyAsync(t => t.UserId == user.Id)));
        }
    }
}
