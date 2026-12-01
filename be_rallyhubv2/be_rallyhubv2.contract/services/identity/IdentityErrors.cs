using be_rallyhubv2.contract.abstractions.results;

namespace be_rallyhubv2.contract.services.identity;

public static class IdentityErrors
{
    public static readonly Error EmailTaken = Error.Conflict("Identity.EmailTaken");
    
    public static readonly Error InvalidCredentials = Error.Unauthorized("Identity.InvalidCredentials");
    public static readonly Error InvalidRefreshToken = Error.Unauthorized("Identity.InvalidRefreshToken");
    public static readonly Error InvalidGoogleToken = Error.Unauthorized("Identity.InvalidGoogleToken");
    public static readonly Error EmailNotVerified = Error.Forbidden("Identity.EmailNotVerified");
    public static readonly Error AccountBanned = Error.Forbidden("Identity.AccountBanned");
    public static readonly Error GoogleEmailNotVerified = Error.Forbidden("Identity.GoogleEmailNotVerified");

    public static readonly Error EmailRequired = Error.Validation("Identity.EmailRequired");
    public static readonly Error EmailInvalid = Error.Validation("Identity.EmailInvalid");
    public static readonly Error PasswordRequired = Error.Validation("Identity.PasswordRequired");
    public static readonly Error IdTokenRequired = Error.Validation("Identity.IdTokenRequired");
}