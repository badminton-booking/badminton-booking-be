using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.services;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.features.identity;

public class ResetPasswordTests
{
    private const string Email = "an@gmail.com";
    private const string Code = "123456";
    private const string Password = "caulong456";
    private readonly FakeUserRepository _users = new();
    private readonly FakeVerificationCodeStore _store = new();
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly FixedTimeProvider _time = new(DateTimeOffset.UnixEpoch);
    private readonly Pbkdf2PasswordHasher _hasher = new(Options.Create(
        new PasswordHashingOptions { Pepper = "test-pepper-test-pepper", Iterations = 10_000 }));

    private Task<Result> HandleAsync() =>
        new ResetPasswordHandler(_store, _users, new FakeTokenService(), _hasher, _tokens, _time)
            .Handle(new ResetPasswordCommand(" An@Gmail.com ", Code, Password), default);

    private User AddUser()
    {
        var user = new User { Id = Guid.NewGuid(), Email = Email, Status = UserStatus.NotVerified, PasswordHash = "old" };
        _users.Existing.Add(user);
        return user;
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T05")]
    [InlineData("", Code, Password, "Identity.EmailRequired")]
    [InlineData("an@", Code, Password, "Identity.EmailInvalid")]
    [InlineData(Email, "", Password, "Identity.VerificationCodeInvalid")]
    [InlineData(Email, "12a456", Password, "Identity.VerificationCodeInvalid")]
    [InlineData(Email, "12345", Password, "Identity.VerificationCodeInvalid")]
    [InlineData(Email, Code, "", "Identity.PasswordWeak")]
    [InlineData(Email, Code, "cau1", "Identity.PasswordWeak")]
    [InlineData(Email, Code, "12345678", "Identity.PasswordWeak")]
    [InlineData(Email, Code, "abcdefgh", "Identity.PasswordWeak")]
    public void Invalid_fields_return_the_expected_code(string email, string code, string password, string error)
    {
        var result = new ResetPasswordValidator().Validate(new ResetPasswordCommand(email, code, password));

        Assert.Equal(error, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T05")]
    public void Password_length_limit_is_128()
    {
        var validator = new ResetPasswordValidator();
        var password = new string('a', 127) + "1";

        Assert.True(validator.Validate(new ResetPasswordCommand(Email, Code, password)).IsValid);
        var result = validator.Validate(new ResetPasswordCommand(Email, Code, password + "2"));
        Assert.Equal("Identity.PasswordWeak", Assert.Single(result.Errors).ErrorCode);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T06")]
    [InlineData(CodeAttemptOutcome.Wrong, "Identity.ResetCodeInvalid")]
    [InlineData(CodeAttemptOutcome.Expired, "Identity.ResetCodeExpired")]
    [InlineData(CodeAttemptOutcome.NoCode, "Identity.ResetCodeExpired")]
    [InlineData(CodeAttemptOutcome.AlreadyUsed, "Identity.ResetCodeExpired")]
    public async Task Rejected_code_preserves_password_and_sessions(CodeAttemptOutcome outcome, string error)
    {
        var user = AddUser();
        _store.AttemptResult = outcome;

        var result = await HandleAsync();

        Assert.Equal(error, Assert.Single(result.Errors).Code);
        Assert.Equal("old", user.PasswordHash);
        Assert.Equal(UserStatus.NotVerified, user.Status);
        Assert.Empty(_tokens.RevokedAll);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T07")]
    public async Task Unknown_email_does_not_consume_code()
    {
        var result = await HandleAsync();

        Assert.Equal("Identity.ResetCodeInvalid", Assert.Single(result.Errors).Code);
        Assert.Empty(_store.ResetAttempts);
        Assert.Empty(_tokens.RevokedAll);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T07")]
    public async Task Ban_committed_while_waiting_for_lock_is_checked_before_code()
    {
        var user = AddUser();
        _users.OnReload = reloaded => reloaded.Status = UserStatus.Banned;

        var result = await HandleAsync();

        Assert.Equal("Identity.AccountBanned", Assert.Single(result.Errors).Code);
        Assert.Equal(user.Id, Assert.Single(_users.Locked));
        Assert.Empty(_store.ResetAttempts);
        Assert.Empty(_tokens.RevokedAll);
        Assert.Equal("old", user.PasswordHash);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T08")]
    public async Task Valid_code_verifies_user_changes_hash_and_revokes_all_families()
    {
        var user = AddUser();
        _users.OnReload = _ => Assert.Empty(_store.ResetAttempts);

        var result = await HandleAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, Assert.Single(_users.Locked));
        Assert.Equal((Email, $"hash({Email}:{Code})"), Assert.Single(_store.ResetAttempts));
        Assert.True(_hasher.Verify(Password, user.PasswordHash!));
        Assert.Equal(UserStatus.Verified, user.Status);
        Assert.Equal(_time.GetUtcNow(), user.EmailVerifiedAt);
        var revoked = Assert.Single(_tokens.RevokedAll);
        Assert.Equal(user.Id, revoked.UserId);
        Assert.Null(revoked.ExceptFamilyId);
    }
}
