using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features.identity;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Existing { get; } = [];
    public List<User> Added { get; } = [];
    public List<Guid> Locked { get; } = [];
    public int EmailLookups { get; private set; }

    public Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken)
    {
        EmailLookups++;
        return Task.FromResult(Existing.SingleOrDefault(user => user.Email == email));
    }

    public void Add(User entity) => Added.Add(entity);

    public Task<User?> GetByExternalLoginAsync(ExternalLoginProvider provider, string subject, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    public Task<User?> GetDetailsAsync(Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => Task.FromResult(Existing.SingleOrDefault(user => user.Id == id));

    public void Remove(User entity) => throw new NotSupportedException();

    public Task LockAsync(Guid userId, CancellationToken cancellationToken)
    {
        Locked.Add(userId);
        return Task.CompletedTask;
    }

    public Action<User>? OnReload { get; set; }

    public async Task LockAndReloadAsync(User user, CancellationToken cancellationToken)
    {
        await LockAsync(user.Id, cancellationToken);
        OnReload?.Invoke(user);
    }
}

internal sealed class FakeRoleRepository : IRoleRepository
{
    public Role Customer { get; } = new() { Id = Guid.NewGuid(), RoleKey = RoleKey.Customer, Name = "Customer" };

    public Task<Role> GetByKeyAsync(RoleKey roleKey, CancellationToken cancellationToken)
        => roleKey == RoleKey.Customer ? Task.FromResult(Customer) : throw new NotSupportedException();

    public Task<Role?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Add(Role entity) => throw new NotSupportedException();

    public void Remove(Role entity) => throw new NotSupportedException();
}

internal sealed class FakeVerificationCodeStore : IVerificationCodeStore
{
    public bool Down { get; set; }
    public List<(string Email, string CodeHash)> Issued { get; } = [];

    public Task EnsureAvailableAsync(CancellationToken cancellationToken)
        => Down ? throw new VerificationStoreUnavailableException("down") : Task.CompletedTask;

    public Task<IssueOutcome> IssueAsync(string email, string codeHash, CancellationToken cancellationToken)
    {
        Issued.Add((email, codeHash));
        return Task.FromResult(IssueResult);
    }

    public List<(string Email, string CodeHash)> ResetRequests { get; } = [];

    public Task<IssueOutcome> IssueResetAsync(string email, string codeHash, CancellationToken cancellationToken)
    {
        ResetRequests.Add((email, codeHash));
        return Task.FromResult(IssueResult);
    }

    public IssueOutcome IssueResult { get; set; } = IssueOutcome.Issued;

    public CodeAttemptOutcome AttemptResult { get; set; } = CodeAttemptOutcome.Verified;
    public List<(string Email, string CodeHash, bool PasswordOk)> Attempts { get; } = [];

    public Task<CodeAttemptOutcome> AttemptAsync(string email, string codeHash, bool passwordOk,
        CancellationToken cancellationToken)
    {
        Attempts.Add((email, codeHash, passwordOk));
        return Task.FromResult(AttemptResult);
    }

    public List<(string Email, string CodeHash)> ResetAttempts { get; } = [];

    public Task<CodeAttemptOutcome> AttemptResetAsync(string email, string codeHash, CancellationToken cancellationToken)
    {
        ResetAttempts.Add((email, codeHash));
        return Task.FromResult(AttemptResult);
    }
}

internal sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
{
    public List<RefreshToken> Added { get; } = [];
    public List<(Guid UserId, Guid? ExceptFamilyId)> RevokedAll { get; } = [];

    public void Add(RefreshToken entity) => Added.Add(entity);

    public List<RefreshToken> Existing { get; } = [];

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken cancellationToken)
        => Task.FromResult(Existing.SingleOrDefault(token => token.TokenHash == tokenHash));

    public Task<bool> TryRevokeAsync(Guid tokenId, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<RefreshToken?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Remove(RefreshToken entity) => throw new NotSupportedException();

    public Task RevokeAllAsync(Guid userId, Guid? exceptFamilyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        RevokedAll.Add((userId, exceptFamilyId));
        return Task.CompletedTask;
    }
}

internal sealed class CountingPasswordHasher(IPasswordHasher inner) : IPasswordHasher
{
    public int HashCalls { get; private set; }
    public int VerifyCalls { get; private set; }

    public string Hash(string password)
    {
        HashCalls++;
        return inner.Hash(password);
    }

    public bool Verify(string password, string passwordHash)
    {
        VerifyCalls++;
        return inner.Verify(password, passwordHash);
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class CapturingEmailSender : IEmailSender
{
    public bool Fail { get; set; }
    public List<EmailMessage> Sent { get; } = [];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (Fail) throw new InvalidOperationException("SMTP down");

        Sent.Add(message);
        return Task.CompletedTask;
    }
}

// Băm "nhìn thấy được" để test so được mã trong email với mã đã đưa vào kho
internal sealed class FakeTokenService : ITokenService
{
    public TimeSpan AccessTokenLifetime => TimeSpan.Zero;
    public TimeSpan RefreshTokenLifetime => TimeSpan.Zero;

    public string HashToken(string token) => $"hash({token})";

    public string CreateAccessToken(Guid userId, IEnumerable<string> roles) => "access";

    public string CreateRefreshToken() => "refresh";
}
