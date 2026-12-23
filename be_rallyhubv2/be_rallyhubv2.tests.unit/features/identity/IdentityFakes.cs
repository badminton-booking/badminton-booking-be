using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features.identity;

internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Existing { get; } = [];
    public List<User> Added { get; } = [];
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

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();

    public void Remove(User entity) => throw new NotSupportedException();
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
        return Task.FromResult(IssueOutcome.Issued);
    }

    public Task<CodeAttemptOutcome> AttemptAsync(string email, string codeHash, bool passwordOk,
        CancellationToken cancellationToken)
        => Task.FromResult(CodeAttemptOutcome.Verified);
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

    public string CreateAccessToken(Guid userId, IEnumerable<string> roles) => throw new NotSupportedException();

    public string CreateRefreshToken() => throw new NotSupportedException();
}
