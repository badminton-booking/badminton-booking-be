namespace be_rallyhubv2.application.features.identity;

public static class Response
{
    public sealed record UserInfo(
        Guid Id,
        string Email,
        string FullName,
        string? AvatarUrl,
        IReadOnlyList<string> Roles,
        IReadOnlyList<string> Permissions);
    
    
    public sealed record Tokens(string AccessToken, TimeSpan AccessTokenLifeTime,string RefreshToken, TimeSpan RefreshTokenLifeTime);

    //Token chỉ đi từ handler tới enpoint ghi vào cookie, không trả về trực tiếp cho client
    public sealed record Session(UserInfo User, Tokens Tokens);
    //Session = null: phát hiện token cũ bị dừng lại, để thu hồi cả chuỗi 
    public sealed record RefreshOutcome(Session? Session);
}