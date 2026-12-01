using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.services.identity;
using be_rallyhubv2.presentation.abstractions;
using be_rallyhubv2.presentation.security;
using Carter;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace be_rallyhubv2.presentation.apis;

public sealed class AuthApi: ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {

        var group = MapApiGroup(app, "Auth", "auth");

        group.MapPost("login", Login)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<Response.UserInfo>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("google", GoogleLogin)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<Response.UserInfo>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        
        group.MapPost("refresh", Refresh)
            .Produces<Response.UserInfo>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        
        group.MapPost("logout", Logout)
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet("me", Me)
            .RequireAuthorization()
            .Produces<Response.UserInfo>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

    }

    private static async Task<IResult> Login(Request.LoginRequest body, ISender sender,
        AuthCookieService cookies, HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new Command.Login(body.Email, body.Password), cancellationToken);

        return SignIn(context, cookies, result);
    }

    private static async Task<IResult> GoogleLogin(Request.GoogleLoginRequest  body, ISender sender, AuthCookieService cookies,
        HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new Command.GoogleLogin(body.IdToken), cancellationToken);
        
        return SignIn(context, cookies, result);
    }
    
    private static async Task<IResult> Refresh(ISender sender, AuthCookieService cookies, HttpContext context,
        CancellationToken cancellationToken)
    {
        var refreshToken = context.Request.Cookies[AuthCookieNames.RefreshToken];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            var result = await sender.Send(new Command.RefreshSession(refreshToken), cancellationToken);

            if (result.IsSuccess && result.Value.Session is { } session)
                return SignIn(context, cookies, Result<Response.Session>.Success(session));
        }
        //Mọi trường hợp refresh thất bại: xóa cookie, bắt đăng nhập lại
        cookies.ClearAuthCookies(context.Response);
        return  ToProblem(context, Result.Failure(IdentityErrors.InvalidRefreshToken));
    }
    
    private static async Task<IResult> Logout(ISender sender, AuthCookieService cookies, HttpContext context,
        CancellationToken cancellationToken)
    {
        var refreshToken = context.Request.Cookies[AuthCookieNames.RefreshToken];
        var result = await sender.Send(new Command.Logout(refreshToken), cancellationToken);
        
        cookies.ClearAuthCookies(context.Response);

        return ToResponse(context, result);
    }
    
    private static async Task<IResult> Me(ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new Query.GetMe(), cancellationToken ));
    
    private static IResult SignIn(HttpContext context, AuthCookieService cookies, Result<Response.Session> result)
    {
        if (result.IsFailure)
            return ToProblem(context, result);

        var tokens = result.Value.Tokens;
        cookies.SetAuthCookies(
            context.Response,
            tokens.AccessToken,
            tokens.AccessTokenLifeTime,
            tokens.RefreshToken,
            tokens.RefreshTokenLifeTime);

        return Results.Ok(result.Value.User);
    }
}