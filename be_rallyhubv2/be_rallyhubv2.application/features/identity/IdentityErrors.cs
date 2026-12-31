using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.identity;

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

    public static readonly Error PasswordWeak = Error.Validation("Identity.PasswordWeak");
    public static readonly Error FullNameInvalid = Error.Validation("Identity.FullNameInvalid");
    public static readonly Error CodeRequestTooMany = Error.Failure("Identity.CodeRequestTooMany");
    public static readonly Error VerificationFailed = Error.Unauthorized("Identity.VerificationFailed");
    public static readonly Error VerificationCodeExpired = Error.Failure("Identity.VerificationCodeExpired");
    public static readonly Error EmailAlreadyVerified = Error.Conflict("Identity.EmailAlreadyVerified");
    public static readonly Error EmailNotRegistered = Error.NotFound("Identity.EmailNotRegistered");
    public static readonly Error VerificationCodeInvalid = Error.Validation("Identity.VerificationCodeInvalid");
    public static readonly Error RegistrationBanned = Error.Forbidden("Identity.RegistrationBanned");

<<<<<<< HEAD
    public static readonly Error DocumentTypeRequired = Error.Validation("Identity.DocumentTypeRequired");
    public static readonly Error DocumentImageRequired = Error.Validation("Identity.DocumentImageRequired");
    public static readonly Error DocumentImageTooLarge = Error.Validation("Identity.DocumentImageTooLarge");
    public static readonly Error DocumentImageInvalid = Error.Validation("Identity.DocumentImageInvalid");
    public static readonly Error DocumentUploadTooMany = Error.Failure("Identity.DocumentUploadTooMany");

}
=======
    // Quên và đổi mật khẩu (TDD-IDENTITY-002 mục 8)
    public static readonly Error ResetCodeInvalid = Error.Failure("Identity.ResetCodeInvalid");
    public static readonly Error ResetCodeExpired = Error.Failure("Identity.ResetCodeExpired");
    public static readonly Error CurrentPasswordWrong = Error.Failure("Identity.CurrentPasswordWrong");
    public static readonly Error PasswordNotSet = Error.Conflict("Identity.PasswordNotSet");
    public static readonly Error PasswordUnchanged = Error.Failure("Identity.PasswordUnchanged");
}
>>>>>>> origin/feature/identity-password
