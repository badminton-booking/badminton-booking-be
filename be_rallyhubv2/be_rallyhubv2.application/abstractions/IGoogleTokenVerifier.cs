namespace be_rallyhubv2.application.abstractions;

public sealed record GoogleIdentity(string Subject, string Email, bool EmailVerified, string? FullName, string? PictureUrl);

public interface IGoogleTokenVerifier
{
    Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken);
}