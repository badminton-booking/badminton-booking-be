using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

// Factory riêng cho ca cần tua giờ
public sealed class TimedRegisterApiFactory : RegisterApiFactory
{
    public AdvanceableTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Time));
    }
}

// Các ca cần gửi lại mã (một phần T24, T27, T28, T29, T30): bổ sung khi có resend-verification
public class VerifyEmailApiTests(RegisterApiFactory factory) : IClassFixture<RegisterApiFactory>
{
    private const string Password = "caulong123";

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private static HttpClient BrowserClient(ApiFactory api)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        return client;
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email,
        string password = Password, string fullName = "Nguyễn Văn An")
        => client.PostAsJsonAsync("/api/v1/auth/register", new { email, password, fullName });

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, string email, string code, string password = Password)
        => client.PostAsJsonAsync("/api/v1/auth/verify-email", new { email, password, code });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password = Password)
        => client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    // Đăng ký rồi đọc mã trong email vừa gửi
    private static async Task<string> RegisterForCodeAsync(RegisterApiFactory api, HttpClient client, string email)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, email)).StatusCode);
        return CapturingEmailSender.CodeIn(Assert.Single(api.Emails.To(email)));
    }

    private static string WrongCode(string code) => code == "000000" ? "111111" : "000000";

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<JsonElement>();

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await JsonAsync(response)).GetProperty("code").GetString());
    }

    private static Task<User> FindAsync(RegisterApiFactory api, string email)
        => api.QueryAsync(db => db.Set<User>().Include(u => u.Profile).SingleAsync(u => u.Email == email));

    [Fact]
    [Trait("Spec", "TDD-IDENTITY-001/T22")]
    [Trait("Spec", "TDD-IDENTITY-001/T23")]
    public async Task Verifying_the_code_activates_the_account_and_signs_in()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        Assert.Equal(HttpStatusCode.NoContent,
            (await RegisterAsync(client, $"  {email.ToUpperInvariant()} ", fullName: "  Nguyễn Văn An  ")).StatusCode);
        var code = CapturingEmailSender.CodeIn(Assert.Single(factory.Emails.To(email)));

        var response = await VerifyAsync(client, email, code);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, response.Headers.GetValues("Set-Cookie").Count());
        var me = await JsonAsync(await client.GetAsync("/api/v1/auth/me"));
        Assert.Equal("Nguyễn Văn An", me.GetProperty("fullName").GetString());
        Assert.Equal("CUSTOMER", Assert.Single(me.GetProperty("roles").EnumerateArray()).GetString());
        var user = await FindAsync(factory, email);
        Assert.Equal(UserStatus.Verified, user.Status);
        Assert.NotNull(user.EmailVerifiedAt);

        await client.PostAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, email)).StatusCode);
        await AssertProblemAsync(await RegisterAsync(client, email), HttpStatusCode.Conflict, "Identity.EmailTaken");
        Assert.Single(factory.Emails.To(email));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T24")]
    public async Task Registering_again_does_not_change_the_password_or_name()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        var code = await RegisterForCodeAsync(factory, client, email);

        await AssertProblemAsync(await RegisterAsync(client, email, "caulong456", "An Nguyễn"),
            HttpStatusCode.Conflict, "Identity.EmailTaken");
        await AssertProblemAsync(await VerifyAsync(client, email, code, "caulong456"),
            HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
        Assert.Equal(UserStatus.NotVerified, (await FindAsync(factory, email)).Status);

        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, code)).StatusCode);
        Assert.Equal("Nguyễn Văn An", (await FindAsync(factory, email)).Profile!.FullName);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T26")]
    [InlineData("")]
    [InlineData("12a456")]
    [InlineData("12345")]
    public async Task Malformed_code_is_rejected(string code)
    {
        var response = await VerifyAsync(BrowserClient(factory), NewEmail(), code);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var errors = (await JsonAsync(response)).GetProperty("errors");
        Assert.Equal("Identity.VerificationCodeInvalid", errors[0].GetProperty("code").GetString());
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T27")]
    [InlineData(0)]
    [InlineData(2)]
    public async Task Five_wrong_attempts_cancel_the_code(int wrongPasswords)
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        var code = await RegisterForCodeAsync(factory, client, email);

        for (var i = 0; i < 5; i++)
        {
            var response = i < wrongPasswords
                ? await VerifyAsync(client, email, code, "sai-mat-khau-1")
                : await VerifyAsync(client, email, WrongCode(code));
            await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
        }

        await AssertProblemAsync(await VerifyAsync(client, email, code),
            HttpStatusCode.BadRequest, "Identity.VerificationCodeExpired");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T27")]
    public async Task Code_expires_after_15_minutes()
    {
        var api = new TimedRegisterApiFactory();
        await api.InitializeAsync();
        try
        {
            var client = BrowserClient(api);
            var email = NewEmail();
            var code = await RegisterForCodeAsync(api, client, email);

            api.Time.Advance(TimeSpan.FromMinutes(16));

            await AssertProblemAsync(await VerifyAsync(client, email, WrongCode(code)),
                HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
            await AssertProblemAsync(await VerifyAsync(client, email, code),
                HttpStatusCode.BadRequest, "Identity.VerificationCodeExpired");
        }
        finally
        {
            await ((IAsyncLifetime)api).DisposeAsync();
        }
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T30")]
    public async Task Verified_banned_and_unknown_emails_cannot_be_verified()
    {
        var client = BrowserClient(factory);
        var (verified, google, banned) = (NewEmail(), NewEmail(), NewEmail());
        await factory.AddUserAsync(verified, Password, UserStatus.Verified);
        await factory.AddUserAsync(google, null, UserStatus.Verified);
        await factory.AddUserAsync(banned, Password, UserStatus.Banned);

        await AssertProblemAsync(await VerifyAsync(client, verified, "123456"), HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
        await AssertProblemAsync(await VerifyAsync(client, google, "123456"), HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
        await AssertProblemAsync(await VerifyAsync(client, banned, "123456"), HttpStatusCode.Forbidden, "Identity.RegistrationBanned");
        await AssertProblemAsync(await VerifyAsync(client, NewEmail(), "123456"), HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T31")]
    public async Task Google_takeover_makes_the_emailed_code_useless()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        var code = await RegisterForCodeAsync(factory, client, email);
        var google = await client.PostAsJsonAsync("/api/v1/auth/google", new { idToken = $"sub-{email}|{email}|True" });
        Assert.Equal(HttpStatusCode.OK, google.StatusCode);

        await AssertProblemAsync(await VerifyAsync(client, email, code), HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T33")]
    public async Task Two_simultaneous_verifications_sign_in_once()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        var code = await RegisterForCodeAsync(factory, client, email);

        var responses = await Task.WhenAll(VerifyAsync(client, email, code), VerifyAsync(client, email, code));

        var loser = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.OK);
        await AssertProblemAsync(loser, HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
    }
}
