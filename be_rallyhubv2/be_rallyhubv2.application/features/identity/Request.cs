namespace be_rallyhubv2.application.features.identity;

public static class Request
{
    public sealed record LoginRequest(string Email, string Password);

    public sealed record GoogleLoginRequest(string IdToken);
}