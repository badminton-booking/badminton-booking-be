using be_rallyhubv2.application.common;

namespace be_rallyhubv2.application.features.identity;

public static class Command
{
    public sealed record Login(string Email, string Password): ICommand<Response.Session>, ISensitiveRequest;
    
    public sealed record GoogleLogin(string IdToken): ICommand<Response.Session>, ISensitiveRequest;
    
    public sealed record RefreshSession(string RefreshToken): ICommand<Response.RefreshOutcome>,  ISensitiveRequest;
    
    public sealed record Logout(string? RefreshToken): ICommand, ISensitiveRequest;
}