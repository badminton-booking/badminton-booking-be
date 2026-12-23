using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using Microsoft.EntityFrameworkCore;

namespace be_rallyhubv2.tests.integration.api;

// Giờ chỉ tua tới, mỗi ca dùng email riêng nên dùng chung một factory được
public class ResendVerificationApiTests(TimedRegisterApiFactory factory) : IClassFixture<TimedRegisterApiFactory>
{
    private const string Password = "caulong123";

    private static string NewEmail() => $"{Guid.NewGuid():N}@example.com";

    private HttpClient BrowserClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        return client;
    }

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string email, string password = Password)
        => client.PostAsJsonAsync("/api/v1/auth/register", new { email, password, fullName = "Nguyễn Văn An" });

    private static Task<HttpResponseMessage> VerifyAsync(HttpClient client, string email, string code, string password = Password)
        => client.PostAsJsonAsync("/api/v1/auth/verify-email", new { email, password, code });

    private static Task<HttpResponseMessage> ResendAsync(HttpClient client, string email)
        => client.PostAsJsonAsync("/api/v1/auth/resend-verification", new { email });

    private int EmailCount(string email) => factory.Emails.To(email).Count;

    private string LatestCode(string email) => CapturingEmailSender.CodeIn(factory.Emails.To(email)[^1]);

    private async Task<string> RegisterForCodeAsync(HttpClient client, string email, string password = Password)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, email, password)).StatusCode);
        return LatestCode(email);
    }

    private void Wait(int seconds) => factory.Time.Advance(TimeSpan.FromSeconds(seconds));

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal(code, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString());
    }

    private Task<UserStatus> StatusAsync(string email)
        => factory.QueryAsync(db => db.Set<User>().Where(u => u.Email == email).Select(u => u.Status).SingleAsync());

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T24")]
    public async Task Owner_of_the_email_cannot_verify_an_account_someone_else_registered()
    {
        var client = BrowserClient();
        var email = NewEmail();
        await RegisterForCodeAsync(client, email, "binh1234"); // Bình đăng ký trước bằng email của An
        await AssertProblemAsync(await RegisterAsync(client, email), HttpStatusCode.Conflict, "Identity.EmailTaken");

        Wait(60);
        Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);

        await AssertProblemAsync(await VerifyAsync(client, email, LatestCode(email)),
            HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
        Assert.Equal(UserStatus.NotVerified, await StatusAsync(email));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T27")]
    public async Task A_new_code_works_after_the_old_one_was_cancelled()
    {
        var client = BrowserClient();
        var email = NewEmail();
        var code = await RegisterForCodeAsync(client, email);
        var wrong = code == "000000" ? "111111" : "000000";
        for (var i = 0; i < 5; i++) await VerifyAsync(client, email, wrong);
        await AssertProblemAsync(await VerifyAsync(client, email, code),
            HttpStatusCode.BadRequest, "Identity.VerificationCodeExpired");

        Wait(60);
        Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, LatestCode(email))).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T28")]
    public async Task Resend_waits_60_seconds_and_replaces_the_old_code()
    {
        var client = BrowserClient();
        var email = NewEmail();
        var oldCode = await RegisterForCodeAsync(client, email);

        Wait(30);
        await AssertProblemAsync(await ResendAsync(client, email), HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        Assert.Equal(1, EmailCount(email));

        Wait(30);
        Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);
        Assert.Equal(2, EmailCount(email));
        var newCode = LatestCode(email);

        await AssertProblemAsync(await VerifyAsync(client, email, oldCode),
            HttpStatusCode.Unauthorized, "Identity.VerificationFailed");
        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, newCode)).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T28")]
    public async Task Only_10_codes_are_sent_in_24_hours()
    {
        var client = BrowserClient();
        var email = NewEmail();
        var start = factory.Time.GetUtcNow();
        await RegisterForCodeAsync(client, email);
        for (var i = 0; i < 9; i++)
        {
            Wait(60);
            Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);
        }

        Wait(2 * 60 * 60);
        await AssertProblemAsync(await ResendAsync(client, email), HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        Assert.Equal(10, EmailCount(email));

        factory.Time.Advance(start.AddHours(24) - factory.Time.GetUtcNow());
        Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, LatestCode(email))).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T29")]
    public async Task A_failed_email_counts_as_a_send_and_can_be_resent()
    {
        var client = BrowserClient();
        var email = NewEmail();
        factory.Emails.Fail = true;
        try
        {
            Assert.Equal(HttpStatusCode.NoContent, (await RegisterAsync(client, email)).StatusCode);
            Wait(30);
            await AssertProblemAsync(await ResendAsync(client, email), HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        }
        finally
        {
            factory.Emails.Fail = false;
        }

        Wait(30);
        Assert.Equal(HttpStatusCode.NoContent, (await ResendAsync(client, email)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, LatestCode(email))).StatusCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T30")]
    public async Task Verified_banned_and_unknown_emails_get_no_code()
    {
        var client = BrowserClient();
        var (verified, google, banned, unknown) = (NewEmail(), NewEmail(), NewEmail(), NewEmail());
        await factory.AddUserAsync(verified, Password, UserStatus.Verified);
        await factory.AddUserAsync(google, null, UserStatus.Verified);
        await factory.AddUserAsync(banned, Password, UserStatus.Banned);

        await AssertProblemAsync(await ResendAsync(client, verified), HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
        await AssertProblemAsync(await ResendAsync(client, google), HttpStatusCode.Conflict, "Identity.EmailAlreadyVerified");
        await AssertProblemAsync(await ResendAsync(client, banned), HttpStatusCode.Forbidden, "Identity.RegistrationBanned");
        await AssertProblemAsync(await ResendAsync(client, unknown), HttpStatusCode.NotFound, "Identity.EmailNotRegistered");

        Assert.All(new[] { verified, google, banned, unknown }, email => Assert.Equal(0, EmailCount(email)));
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T26")]
    [InlineData("", "Identity.EmailRequired")]
    [InlineData("an@", "Identity.EmailInvalid")]
    public async Task Invalid_email_is_rejected(string email, string error)
    {
        var response = await ResendAsync(BrowserClient(), email);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(error, problem.GetProperty("errors")[0].GetProperty("code").GetString());
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T33")]
    public async Task Two_simultaneous_resends_send_one_code()
    {
        var client = BrowserClient();
        var email = NewEmail();
        await RegisterForCodeAsync(client, email);
        Wait(60);

        var responses = await Task.WhenAll(ResendAsync(client, email), ResendAsync(client, email));

        var loser = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.NoContent);
        await AssertProblemAsync(loser, HttpStatusCode.BadRequest, "Identity.CodeRequestTooMany");
        Assert.Equal(2, EmailCount(email));
        Assert.Equal(HttpStatusCode.OK, (await VerifyAsync(client, email, LatestCode(email))).StatusCode);
    }
}
