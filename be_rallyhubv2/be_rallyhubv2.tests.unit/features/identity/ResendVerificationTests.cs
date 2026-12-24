using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.tests.unit.behaviors;

namespace be_rallyhubv2.tests.unit.features.identity;

public class ResendVerificationTests
{
    private const string Email = "an@gmail.com";

    private readonly FakeUserRepository _users = new();
    private readonly FakeVerificationCodeStore _store = new();
    private readonly CapturingEmailSender _emails = new();
    private readonly PostCommitActionQueue _queue = new(new ListLogger<PostCommitActionQueue>());

    private Task<Result> ResendAsync(string email = Email)
    {
        var sender = new VerificationCodeSender(_queue, new FakeTokenService(), _store, _emails);
        var handler = new ResendVerificationCommandHandler(_store, _users, sender);

        return handler.Handle(new ResendVerificationCommand(email), default);
    }

    private void AddUser(UserStatus status, string? passwordHash = "stored-hash")
        => _users.Existing.Add(new User { Email = Email, PasswordHash = passwordHash, Status = status });

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T11")]
    [InlineData("", "Identity.EmailRequired")]
    [InlineData("an@", "Identity.EmailInvalid")]
    public void Invalid_email_is_rejected(string email, string error)
    {
        var result = new ResendVerificationValidator().Validate(new ResendVerificationCommand(email));

        Assert.Equal(error, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T11")]
    public async Task Unverified_account_gets_one_new_code_after_commit()
    {
        AddUser(UserStatus.NotVerified);

        var result = await ResendAsync(" An@Gmail.com ");

        Assert.True(result.IsSuccess);
        Assert.Empty(_emails.Sent);
        await _queue.RunAllAsync(default);
        var message = Assert.Single(_emails.Sent);
        Assert.Equal(Email, message.To);
        var (issuedEmail, codeHash) = Assert.Single(_store.Issued);
        Assert.Equal(Email, issuedEmail);
        var code = codeHash[$"hash({Email}:".Length..^1];
        Assert.Contains($">{code}<", message.HtmlBody); // mã trong email đúng là mã đã lưu
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T11")]
    public async Task Denied_request_sends_no_email()
    {
        AddUser(UserStatus.NotVerified);
        _store.IssueResult = IssueOutcome.Denied;

        var result = await ResendAsync();

        Assert.Equal("Identity.CodeRequestTooMany", Assert.Single(result.Errors).Code);
        await _queue.RunAllAsync(default);
        Assert.Empty(_emails.Sent);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T11")]
    [InlineData(UserStatus.Verified, "stored-hash", "Identity.EmailAlreadyVerified")]
    [InlineData(UserStatus.Verified, null, "Identity.EmailAlreadyVerified")] // tài khoản Google
    [InlineData(UserStatus.Banned, "stored-hash", "Identity.RegistrationBanned")]
    public async Task Verified_or_banned_accounts_get_no_code(UserStatus status, string? passwordHash, string error)
    {
        AddUser(status, passwordHash);

        var result = await ResendAsync();

        Assert.Equal(error, Assert.Single(result.Errors).Code);
        Assert.Empty(_store.Issued);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T11")]
    public async Task Unknown_email_gets_no_code()
    {
        var result = await ResendAsync();

        Assert.Equal("Identity.EmailNotRegistered", Assert.Single(result.Errors).Code);
        Assert.Empty(_store.Issued);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T12")]
    public async Task Unavailable_store_stops_before_reading_the_account()
    {
        _store.Down = true;

        await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => ResendAsync());

        Assert.Equal(0, _users.EmailLookups);
    }
}
