using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.tests.unit.behaviors;

namespace be_rallyhubv2.tests.unit.features.identity;

public class ForgotPasswordTests
{
    private const string Email = "an@gmail.com";
    private readonly FakeUserRepository _users = new();
    private readonly FakeVerificationCodeStore _store = new();
    private readonly CapturingEmailSender _emails = new();
    private readonly PostCommitActionQueue _queue = new(new ListLogger<PostCommitActionQueue>());

    private Task<Result> HandleAsync()
    {
        var sender = new VerificationCodeSender(_queue, new FakeTokenService(), _store, _emails);
        return new ForgotPasswordHandler(_store, _users, sender)
            .Handle(new ForgotPasswordCommand(" An@Gmail.com "), default);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T01")]
    [InlineData(null, "Identity.EmailRequired")]
    [InlineData("", "Identity.EmailRequired")]
    [InlineData("an@", "Identity.EmailInvalid")]
    public void Rejects_missing_or_invalid_email(string? email, string code)
    {
        var result = new ForgotPasswordValidator().Validate(new ForgotPasswordCommand(email!));

        Assert.Equal(code, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T01")]
    public void Rejects_email_longer_than_320_characters()
    {
        var email = new string('a', 315) + "@x.com";
        var result = new ForgotPasswordValidator().Validate(new ForgotPasswordCommand(email));

        Assert.Equal("Identity.EmailInvalid", Assert.Single(result.Errors).ErrorCode);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T02")]
    [InlineData(false, "Identity.EmailNotRegistered")]
    [InlineData(true, "Identity.AccountBanned")]
    public async Task Missing_or_banned_user_gets_no_code(bool banned, string code)
    {
        if (banned)
            _users.Existing.Add(new User { Email = Email, Status = UserStatus.Banned });

        var result = await HandleAsync();

        Assert.Equal(code, Assert.Single(result.Errors).Code);
        Assert.Empty(_store.ResetRequests);
        Assert.Empty(_store.Issued);
        await _queue.RunAllAsync(default);
        Assert.Empty(_emails.Sent);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T03")]
    [InlineData(UserStatus.NotVerified, "hash")]
    [InlineData(UserStatus.Verified, "hash")]
    [InlineData(UserStatus.Verified, null)]
    public async Task Eligible_user_receives_reset_code_only_after_commit(UserStatus status, string? hash)
    {
        _users.Existing.Add(new User { Email = Email, Status = status, PasswordHash = hash });

        var result = await HandleAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(Email, Assert.Single(_store.ResetRequests).Email);
        Assert.Empty(_store.Issued);
        Assert.Empty(_emails.Sent);
        await _queue.RunAllAsync(default);
        Assert.Equal(Email, Assert.Single(_emails.Sent).To);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T04")]
    public async Task Denied_request_does_not_queue_email()
    {
        _users.Existing.Add(new User { Email = Email, Status = UserStatus.Verified });
        _store.IssueResult = IssueOutcome.Denied;

        var result = await HandleAsync();

        Assert.Equal("Identity.CodeRequestTooMany", Assert.Single(result.Errors).Code);
        Assert.Single(_store.ResetRequests);
        await _queue.RunAllAsync(default);
        Assert.Empty(_emails.Sent);
    }
}
