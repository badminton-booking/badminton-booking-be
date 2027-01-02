namespace be_rallyhubv2.application.common;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken);
    Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken);
    Task RemoveAsync(string key, CancellationToken cancellationToken);
}

public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
}

public sealed record EmailMessage(string To, string Subject, string HtmlBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public sealed record FileUpload(Stream Content, string FileName, string ContentType, string Folder);

public sealed record StoredFile(string Url, string StorageKey);

public interface IFileStorage
{
    Task<StoredFile> UploadAsync(FileUpload upload, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);

    // Ảnh riêng tư: chỉ trả storage key, không có đường link công khai
    Task<string> UploadPrivateAsync(FileUpload upload, CancellationToken cancellationToken);
    Task DeletePrivateAsync(string storageKey, CancellationToken cancellationToken);
}

public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? FullName, string? PictureUrl);

public interface IGoogleTokenVerifier
{
    Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenService
{
    TimeSpan AccessTokenLifetime { get; }
    TimeSpan RefreshTokenLifetime { get; }

    string CreateAccessToken(Guid userId, IEnumerable<string> roles);
    string CreateRefreshToken();
    string HashToken(string token);
}

public enum IssueOutcome
{
    Issued,
    Denied
}

public enum CodeAttemptOutcome
{
    Verified,
    Wrong,
    Expired,
    NoCode,
    AlreadyUsed
}
public interface IVerificationCodeStore
{
    Task EnsureAvailableAsync(CancellationToken cancellationToken);
    Task<IssueOutcome> IssueAsync(string email, string codeHash, CancellationToken cancellationToken);
    Task<IssueOutcome> IssueResetAsync(string email, string codeHash, CancellationToken cancellationToken);
    Task<CodeAttemptOutcome> AttemptAsync(string email, string codeHash, bool passwordOk, CancellationToken cancellationToken);
    Task<CodeAttemptOutcome> AttemptResetAsync(string email, string codeHash, CancellationToken cancellationToken);
}

public sealed class VerificationStoreUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
