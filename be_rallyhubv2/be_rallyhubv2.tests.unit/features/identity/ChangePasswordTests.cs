using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.services;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.unit.features.identity;

public class ChangePasswordTests
{
    private const string Old = "caulong123";
    private const string New = "caulong456";
    private readonly FakeUserRepository _users = new();
    private readonly FakeRefreshTokenRepository _tokens = new();
    private readonly User _user = new() { Id = Guid.NewGuid(), Status = UserStatus.Verified };
    private readonly Pbkdf2PasswordHasher _hasher = new(Options.Create(
        new PasswordHashingOptions { Pepper = "test-pepper-test-pepper", Iterations = 10_000 }));

    private sealed record CurrentUser(Guid? UserId) : ICurrentUser
    {
        public bool IsAuthenticated => UserId.HasValue;
    }

    private Task<Result> ChangeAsync(string current, string next, string? cookie = null)
    {
        _users.Existing.Add(_user);
        var handler = new ChangePasswordHandler(new CurrentUser(_user.Id), _users, _hasher,
            new FakeTokenService(), _tokens, TimeProvider.System);
        return handler.Handle(new ChangePasswordCommand(current, next, cookie), default);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-002/T09")]
    public void Missing_current_and_weak_new_password_are_reported_separately()
    {
        var result = new ChangePasswordValidator().Validate(new ChangePasswordCommand("", "cau1", null));

        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, e => e.PropertyName == "CurrentPassword" && e.ErrorCode == "Identity.PasswordRequired");
        Assert.Contains(result.Errors, e => e.PropertyName == "NewPassword" && e.ErrorCode == "Identity.PasswordWeak");
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T10")]
    [InlineData(UserStatus.Banned, true, "wrong123", New, "Identity.AccountBanned")]
    [InlineData(UserStatus.Verified, false, Old, New, "Identity.PasswordNotSet")]
    [InlineData(UserStatus.Verified, true, "wrong123", New, "Identity.CurrentPasswordWrong")]
    [InlineData(UserStatus.Verified, true, Old, Old, "Identity.PasswordUnchanged")]
    [InlineData(UserStatus.Verified, true, "wrong123", "wrong123", "Identity.CurrentPasswordWrong")]
    public async Task Rejected_change_preserves_password_and_sessions(UserStatus status, bool hasPassword,
        string current, string next, string error)
    {
        _user.Status = status;
        var original = _user.PasswordHash = hasPassword ? _hasher.Hash(Old) : null;

        var result = await ChangeAsync(current, next);

        Assert.Equal(error, Assert.Single(result.Errors).Code);
        Assert.Equal(original, _user.PasswordHash);
        Assert.Empty(_tokens.RevokedAll);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-002/T11")]
    [InlineData("own", true)]
    [InlineData("other", false)]
    [InlineData(null, false)]
    public async Task Only_the_current_users_cookie_can_preserve_a_family(string? cookie, bool keepFamily)
    {
        _user.PasswordHash = _hasher.Hash(Old);
        var family = Guid.NewGuid();
        if (cookie != null)
        {
            _tokens.Existing.Add(new RefreshToken
            {
                UserId = keepFamily ? _user.Id : Guid.NewGuid(),
                TokenHash = $"hash({cookie})",
                FamilyId = family
            });
        }

        var result = await ChangeAsync(Old, New, cookie);

        Assert.True(result.IsSuccess);
        Assert.Equal(_user.Id, Assert.Single(_users.Locked));
        Assert.True(_hasher.Verify(New, _user.PasswordHash!));
        var revoked = Assert.Single(_tokens.RevokedAll);
        Assert.Equal(_user.Id, revoked.UserId);
        Assert.Equal(keepFamily ? family : (Guid?)null, revoked.ExceptFamilyId);
    }
}
