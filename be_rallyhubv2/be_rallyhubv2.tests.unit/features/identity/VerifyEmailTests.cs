using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.tests.unit.infrastructure;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.features.identity;

public class VerifyEmailTests
{
    private const string Email = "an@gmail.com";
    private const string Password = "caulong123";
    private const string Code = "482913";
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 8, 0, 0, TimeSpan.Zero);

    private readonly FakeUserRepository _users = new();
    private readonly FakeVerificationCodeStore _store = new();
    private readonly FakeRefreshTokenRepository _refreshTokens = new();

    private readonly CountingPasswordHasher _hasher = new(new Pbkdf2PasswordHasher(Options.Create(
        new PasswordHashingOptions { Pepper = "test-pepper-test-pepper", Iterations = 10_000 })));

    private Task<Result<SessionResponse>> VerifyAsync(string email = Email, string password = Password)
    {
        var time = new FixedTimeProvider(Now);
        var issuer = new SessionIssuer(new FakeTokenService(), _refreshTokens, new FixedPermissionRepository(), time);
        var handler = new VerifyEmailHandler(_users, _store, _hasher, new FakeTokenService(), issuer, time);

        return handler.Handle(new VerifyEmailCommand(email, password, Code), default);
    }

    private User AddUser(UserStatus status, string? password = Password)
    {
        var role = new Role { Id = Guid.NewGuid(), RoleKey = RoleKey.Customer, Name = "Customer" };
        var user = new User
        {
            Email = Email,
            PasswordHash = password is null ? null : _hasher.Hash(password),
            Status = status,
            UserRoles = { new UserRole { RoleId = role.Id, Role = role } }
        };
        _users.Existing.Add(user);

        return user;
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T07")]
    [InlineData(Email, Password, "", "Identity.VerificationCodeInvalid")]
    [InlineData(Email, Password, "12a456", "Identity.VerificationCodeInvalid")]
    [InlineData(Email, Password, "12345", "Identity.VerificationCodeInvalid")]
    [InlineData(Email, Password, "1234567", "Identity.VerificationCodeInvalid")]
    [InlineData("", Password, Code, "Identity.EmailRequired")]
    [InlineData("an@", Password, Code, "Identity.EmailInvalid")]
    [InlineData(Email, "", Code, "Identity.PasswordRequired")]
    public void Invalid_input_reports_exactly_one_error(string email, string password, string code, string error)
    {
        var result = new VerifyEmailValidator().Validate(new VerifyEmailCommand(email, password, code));

        Assert.Equal(error, Assert.Single(result.Errors).ErrorCode);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T07")]
    public void Code_with_leading_zeros_is_valid()
        => Assert.True(new VerifyEmailValidator().Validate(new VerifyEmailCommand(Email, Password, "000123")).IsValid);

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T08")]
    public async Task Correct_code_and_password_verify_the_account_and_sign_in()
    {
        var user = AddUser(UserStatus.NotVerified);

        var result = await VerifyAsync(" An@Gmail.com ");

        Assert.True(result.IsSuccess);
        Assert.Equal(UserStatus.Verified, user.Status);
        Assert.Equal(Now, user.EmailVerifiedAt);
        Assert.Equal("CUSTOMER", Assert.Single(result.Value.User.Roles));
        Assert.Single(_refreshTokens.Added);
        Assert.Equal((Email, $"hash({Email}:{Code})", true), Assert.Single(_store.Attempts));
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T09")]
    [InlineData(CodeAttemptOutcome.Wrong, Password, "Identity.VerificationFailed")]
    [InlineData(CodeAttemptOutcome.Wrong, "sai-mat-khau-1", "Identity.VerificationFailed")]
    [InlineData(CodeAttemptOutcome.Expired, Password, "Identity.VerificationCodeExpired")]
    [InlineData(CodeAttemptOutcome.NoCode, Password, "Identity.VerificationCodeExpired")]
    [InlineData(CodeAttemptOutcome.NoCode, "sai-mat-khau-1", "Identity.VerificationFailed")]
    [InlineData(CodeAttemptOutcome.AlreadyUsed, Password, "Identity.EmailAlreadyVerified")]
    public async Task Failed_attempts_leave_the_account_unverified(CodeAttemptOutcome outcome, string password, string error)
    {
        var user = AddUser(UserStatus.NotVerified);
        _store.AttemptResult = outcome;

        var result = await VerifyAsync(password: password);

        Assert.Equal(error, Assert.Single(result.Errors).Code);
        Assert.Equal(password == Password, Assert.Single(_store.Attempts).PasswordOk);
        Assert.Equal(UserStatus.NotVerified, user.Status);
        Assert.Null(user.EmailVerifiedAt);
        Assert.Empty(_refreshTokens.Added);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-001/T10")]
    [InlineData(UserStatus.Verified, Password, "Identity.EmailAlreadyVerified")]
    [InlineData(UserStatus.Verified, null, "Identity.EmailAlreadyVerified")] // tài khoản Google
    [InlineData(UserStatus.Banned, Password, "Identity.RegistrationBanned")]
    public async Task Verified_or_banned_accounts_are_rejected_before_checking_anything(
        UserStatus status, string? storedPassword, string error)
    {
        AddUser(status, storedPassword);

        var result = await VerifyAsync();

        Assert.Equal(error, Assert.Single(result.Errors).Code);
        Assert.Equal(0, _hasher.VerifyCalls);
        Assert.Empty(_store.Attempts);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T10")]
    public async Task Unknown_email_fails_after_spending_the_hashing_time()
    {
        var result = await VerifyAsync();

        Assert.Equal("Identity.VerificationFailed", Assert.Single(result.Errors).Code);
        Assert.Equal(1, _hasher.HashCalls);
        Assert.Empty(_store.Attempts);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-001/T12")]
    public async Task Unavailable_store_stops_before_reading_the_account()
    {
        _store.Down = true;

        await Assert.ThrowsAsync<VerificationStoreUnavailableException>(() => VerifyAsync());

        Assert.Equal(0, _users.EmailLookups);
    }
}
