using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.tests.integration.api;

// Phần verify-email và resend-verification nằm ở VerifyEmailApiTests, ResendVerificationApiTests
public class RegisterApiTests(RegisterApiFactory factory) : IClassFixture<RegisterApiFactory>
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

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password)
        => client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private Task<User?> FindAsync(RegisterApiFactory api, string email)
        => api.QueryAsync(db => db.Set<User>()
            .Include(u => u.Profile)
            .Include(u => u.UserRoles).ThenInclude(r => r.Role)
            .SingleOrDefaultAsync(u => u.Email == email));

    private Task<int> UserCountAsync() => factory.QueryAsync(db => db.Set<User>().CountAsync());

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T21")]
    public async Task Register_creates_an_unverified_customer_and_emails_a_code()
    {
        var email = NewEmail();

        var response = await RegisterAsync(BrowserClient(factory), email);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var user = await FindAsync(factory, email);
        Assert.Equal(UserStatus.NotVerified, user!.Status);
        Assert.Equal("Nguyễn Văn An", user.Profile!.FullName);
        Assert.Equal(RoleKey.Customer, Assert.Single(user.UserRoles).Role!.RoleKey);
        var message = Assert.Single(factory.Emails.To(email));
        Assert.Equal("Mã xác thực tài khoản RallyHub", message.Subject);
        Assert.Contains("15 phút", message.HtmlBody);
        Assert.Equal(6, CapturingEmailSender.CodeIn(message).Length);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T22")]
    public async Task Email_is_normalized_and_cannot_be_registered_twice()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();

        Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, $"  {email.ToUpperInvariant()} ")).StatusCode);
        var again = await RegisterAsync(client, email);

        await AssertProblemAsync(again, HttpStatusCode.Conflict, "Identity.EmailTaken");
        Assert.Single(factory.Emails.To(email));
        Assert.NotNull(await FindAsync(factory, email));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T25")]
    public async Task Existing_accounts_cannot_register_again()
    {
        var client = BrowserClient(factory);
        var (verified, google, banned) = (NewEmail(), NewEmail(), NewEmail());
        await factory.AddUserAsync(verified, Password, UserStatus.Verified);
        await factory.AddUserAsync(google, null, UserStatus.Verified);
        await factory.AddUserAsync(banned, Password, UserStatus.Banned);
        var emailsBefore = factory.Emails.Count;

        await AssertProblemAsync(await RegisterAsync(client, verified), HttpStatusCode.Conflict, "Identity.EmailTaken");
        await AssertProblemAsync(await RegisterAsync(client, google), HttpStatusCode.Conflict, "Identity.EmailTaken");
        await AssertProblemAsync(await RegisterAsync(client, banned), HttpStatusCode.Forbidden, "Identity.RegistrationBanned");

        Assert.Equal(emailsBefore, factory.Emails.Count);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(client, verified, Password)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T26")]
    public async Task Invalid_input_is_rejected_without_creating_anything()
    {
        var client = BrowserClient(factory);
        var usersBefore = await UserCountAsync();
        var emailsBefore = factory.Emails.Count;
        (string Email, string Password, string FullName, string Code)[] cases =
        [
            ("", Password, "An", "Identity.EmailRequired"),
            ("an@", Password, "An", "Identity.EmailInvalid"),
            (new string('a', 311) + "@gmail.com", Password, "An", "Identity.EmailInvalid"),
            (NewEmail(), "", "An", "Identity.PasswordRequired"),
            (NewEmail(), Password, "   ", "Identity.FullNameInvalid"),
            (NewEmail(), Password, new string('a', 151), "Identity.FullNameInvalid"),
            (NewEmail(), "cau1", "An", "Identity.PasswordWeak"),
            (NewEmail(), "12345678", "An", "Identity.PasswordWeak"),
            (NewEmail(), "abcdefgh", "An", "Identity.PasswordWeak"),
            (NewEmail(), "đđđđđđđ1", "An", "Identity.PasswordWeak"),
            (NewEmail(), new string('a', 128) + "1", "An", "Identity.PasswordWeak")
        ];

        foreach (var (email, password, fullName, code) in cases)
        {
            var response = await RegisterAsync(client, email, password, fullName);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(code, problem.GetProperty("errors")[0].GetProperty("code").GetString());
        }

        Assert.Equal(usersBefore, await UserCountAsync());
        Assert.Equal(emailsBefore, factory.Emails.Count);
        Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, NewEmail(), "caulong1")).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T29")]
    public async Task Failed_email_still_registers_the_account()
    {
        var email = NewEmail();
        factory.Emails.Fail = true;
        try
        {
            var response = await RegisterAsync(BrowserClient(factory), email);

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.NotNull(await FindAsync(factory, email));
        }
        finally
        {
            factory.Emails.Fail = false;
        }
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T31")]
    public async Task Unverified_account_cannot_sign_in_with_password()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        await RegisterAsync(client, email);

        await AssertProblemAsync(await LoginAsync(client, email, Password), HttpStatusCode.Forbidden, "Identity.EmailNotVerified");
        await AssertProblemAsync(await LoginAsync(client, email, "sai-mat-khau-1"), HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");

        Assert.Single(factory.Emails.To(email));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T31")]
    public async Task Google_sign_in_takes_over_an_unverified_account()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();
        await RegisterAsync(client, email);

        var google = await client.PostAsJsonAsync("/api/v1/auth/google", new { idToken = $"sub-{email}|{email}|True" });

        Assert.Equal(HttpStatusCode.OK, google.StatusCode);
        await AssertProblemAsync(await LoginAsync(client, email, Password), HttpStatusCode.Unauthorized, "Identity.InvalidCredentials");
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T33")]
    public async Task Two_simultaneous_registrations_create_one_account()
    {
        var client = BrowserClient(factory);
        var email = NewEmail();

        var responses = await Task.WhenAll(RegisterAsync(client, email), RegisterAsync(client, email));

        var loser = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.NoContent);
        await AssertProblemAsync(loser, HttpStatusCode.Conflict, "Identity.EmailTaken");
        Assert.NotNull(await FindAsync(factory, email));
        Assert.Single(factory.Emails.To(email));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T32")]
    public async Task Hung_redis_returns_500_and_registration_recovers()
    {
        await using var holder = new OwnedFactory<RegisterApiFactory>();
        var api = await holder.StartAsync();
        var client = BrowserClient(api);
        var existing = NewEmail();
        Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, existing)).StatusCode);
        var emailsBefore = api.Emails.Count;
        var rejected = NewEmail();

        await api.PauseRedisAsync();
        await AssertProblemAsync(await RegisterAsync(client, rejected), HttpStatusCode.InternalServerError, "Common.Unexpected");
        await AssertProblemAsync(await RegisterAsync(client, existing), HttpStatusCode.InternalServerError, "Common.Unexpected");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/v1/auth/verify-email",
            new { email = existing, password = Password, code = "123456" }), HttpStatusCode.InternalServerError, "Common.Unexpected");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/v1/auth/resend-verification",
            new { email = existing }), HttpStatusCode.InternalServerError, "Common.Unexpected");
        Assert.Null(await FindAsync(api, rejected));
        Assert.Equal(emailsBefore, api.Emails.Count);

        await api.UnpauseRedisAsync();
        var status = HttpStatusCode.InternalServerError;
        for (var i = 0; i < 60 && status != HttpStatusCode.NoContent; i++)
        {
            await Task.Delay(TimeSpan.FromSeconds(1));
            status = (await RegisterAsync(client, NewEmail())).StatusCode;
        }

        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T34")]
    public async Task Too_many_requests_from_one_ip_are_rejected()
    {
        await using var holder = new OwnedFactory<RateLimitedRegisterApiFactory>();
        var client = BrowserClient(await holder.StartAsync());

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, NewEmail())).StatusCode);

        await AssertProblemAsync(await RegisterAsync(client, NewEmail()), HttpStatusCode.TooManyRequests, "Common.RateLimited");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/v1/auth/verify-email",
            new { email = NewEmail(), password = Password, code = "123456" }), HttpStatusCode.TooManyRequests, "Common.RateLimited");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/v1/auth/resend-verification",
            new { email = NewEmail() }), HttpStatusCode.TooManyRequests, "Common.RateLimited");
    }

    // Factory riêng cho test làm hỏng hạ tầng hoặc đổi cấu hình; luôn dọn container
    private sealed class OwnedFactory<T> : IAsyncDisposable where T : ApiFactory, new()
    {
        private readonly T _factory = new();

        public async Task<T> StartAsync()
        {
            await _factory.InitializeAsync();
            return _factory;
        }

        public async ValueTask DisposeAsync() => await ((IAsyncLifetime)_factory).DisposeAsync();
    }
}
