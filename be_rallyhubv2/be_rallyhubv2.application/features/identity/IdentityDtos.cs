namespace be_rallyhubv2.application.features.identity;

// Body client gửi lên
public sealed record LoginRequest(string Email, string Password);

public sealed record GoogleLoginRequest(string IdToken);

public sealed record RegisterRequest(string Email, string Password, string FullName);

public sealed record VerifyEmailRequest(string Email, string Password, string Code);

public sealed record ResendVerificationRequest(string Email);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Email, string Code, string NewPassword);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

// Dữ liệu trả về
public sealed record UploadOwnerDocumentResponse(Guid DocumentId);

public sealed record UserInfoResponse(
    Guid Id,
    string Email,
    string FullName,
    string? AvatarUrl,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);

public sealed record TokensResponse(string AccessToken, TimeSpan AccessTokenLifeTime, string RefreshToken, TimeSpan RefreshTokenLifeTime);

//Token chỉ đi từ handler tới enpoint ghi vào cookie, không trả về trực tiếp cho client
public sealed record SessionResponse(UserInfoResponse User, TokensResponse Tokens);

//Session = null: phát hiện token cũ bị dừng lại, để thu hồi cả chuỗi
public sealed record RefreshOutcomeResponse(SessionResponse? Session);
