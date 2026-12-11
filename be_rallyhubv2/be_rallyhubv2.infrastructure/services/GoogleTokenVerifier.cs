using be_rallyhubv2.application.common;
using Google.Apis.Auth;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.infrastructure.services;

public class GoogleTokenVerifier(IOptions<GoogleOptions> options, ILogger<GoogleTokenVerifier> logger) : IGoogleTokenVerifier
{
    public async Task<GoogleIdentity?> VerifyAsync(string idToken, CancellationToken cancellationToken)
    {
        var clientId = options.Value.ClientId;
        if (string.IsNullOrEmpty(clientId))
        {
            logger.LogWarning("Google:ClientId is not configured, Google sign-in is disabled.");
            return null;
        }

        try
        {
            //Check signature cuar Google, hạn dùng và đúng ứng dụng của mình (audience)
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { clientId } });

            return new GoogleIdentity(payload.Subject, payload.Email, payload.EmailVerified, payload.Name,
                payload.Picture);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogInformation(ex, "Invalid Google ID token.");
            return null;
        }
    }
}

public sealed class GoogleOptions
{
    public const string SectionName = "Google";

    public string ClientId { get; init; } = string.Empty;
}
