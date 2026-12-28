using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.setup;
using Carter;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace be_rallyhubv2.endpoints;

public sealed class AuthEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {

        var group = MapApiGroup(app, "Auth", "auth");

        group.MapPost("login", Login)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<UserInfoResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("google", GoogleLogin)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<UserInfoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("refresh", Refresh)
            .Produces<UserInfoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("logout", Logout)
            .Produces(StatusCodes.Status204NoContent);

        group.MapGet("me", Me)
            .RequireAuthorization()
            .Produces<UserInfoResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("register", Register)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("verify-email", VerifyEmail)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces<UserInfoResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("resend-verification", ResendVerification)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        
        
        
        group.MapPost("forgot-password", ForgotPassword)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
        
        group.MapPost("reset-password", ResetPassword)
            .RequireRateLimiting(RateLimitPolicies.Auth)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        //TDD-002
        group.MapPost("change-password", ChangePassword)
        .RequireAuthorization()
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status400BadRequest)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status403Forbidden)
        .ProducesProblem(StatusCodes.Status409Conflict)
        .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
        .ProducesProblem(StatusCodes.Status429TooManyRequests)
        .RequireRateLimiting(RateLimitPolicies.Auth);//5rq /1p
    }

    private static async Task<IResult> Login(LoginRequest body, ISender sender,
        AuthCookieService cookies, HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(body.Email, body.Password), cancellationToken);

        return SignIn(context, cookies, result);
    }

    private static async Task<IResult> GoogleLogin(GoogleLoginRequest body, ISender sender, AuthCookieService cookies,
        HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GoogleLoginCommand(body.IdToken), cancellationToken);

        return SignIn(context, cookies, result);
    }

    private static async Task<IResult> Refresh(ISender sender, AuthCookieService cookies, HttpContext context,
        CancellationToken cancellationToken)
    {
        var refreshToken = context.Request.Cookies[AuthCookieNames.RefreshToken];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            var result = await sender.Send(new RefreshSessionCommand(refreshToken), cancellationToken);

            if (result.IsSuccess && result.Value.Session is { } session)
                return SignIn(context, cookies, Result<SessionResponse>.Success(session));
        }
        //Mọi trường hợp refresh thất bại: xóa cookie, bắt đăng nhập lại
        cookies.ClearAuthCookies(context.Response);
        return ToProblem(context, Result.Failure(IdentityErrors.InvalidRefreshToken));
    }

    private static async Task<IResult> Logout(ISender sender, AuthCookieService cookies, HttpContext context,
        CancellationToken cancellationToken)
    {
        var refreshToken = context.Request.Cookies[AuthCookieNames.RefreshToken];
        var result = await sender.Send(new LogoutCommand(refreshToken), cancellationToken);

        cookies.ClearAuthCookies(context.Response);

        return ToResponse(context, result);
    }

    private static async Task<IResult> Me(ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new GetMeQuery(), cancellationToken));

    private static IResult SignIn(HttpContext context, AuthCookieService cookies, Result<SessionResponse> result)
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

    private static async Task<IResult> Register(ISender sender, RegisterRequest request, HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RegisterCommand(request.Email, request.Password, request.FullName), cancellationToken);

        return ToResponse(context, result);
    }

    private static async Task<IResult> VerifyEmail(ISender sender, VerifyEmailRequest request, HttpContext context,
       AuthCookieService cookieService, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new VerifyEmailCommand(request.Email, request.Password, request.Code), cancellationToken);

        return SignIn(context, cookieService, result);
    }

    private static async Task<IResult> ResendVerification(ISender sender, VerifyEmailRequest request, HttpContext context, CancellationToken cancellationToken)
    {
        return ToResponse(context, await sender.Send(new ResendVerificationCommand(request.Email), cancellationToken));
    }

    //change-password
    private static async Task<IResult> ChangePassword(ChangePasswordRequest body,// oldPass và newPass
     ISender sender,
    HttpContext context,
    CancellationToken cancellationToken)
    {
        var refreshToken = context.Request.Cookies[AuthCookieNames.RefreshToken];//lấy refresh
        return ToResponse(context, await sender.Send(new ChangePasswordCommand(body.CurrentPassword, body.NewPassword, refreshToken), cancellationToken));
    }

    
    private static async Task<IResult> ForgotPassword(ISender sender, ForgotPasswordRequest request, HttpContext context, CancellationToken cancellationToken)
    {
        return ToResponse(context, await sender.Send(new ForgotPasswordCommand(request.Email), cancellationToken));
    }
    
    private static async Task<IResult> ResetPassword(ISender sender, ResetPasswordRequest request,
        AuthCookieService cookies, HttpContext context, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ResetPasswordCommand(request.Email, request.Code, request.NewPassword), cancellationToken);

        if (result.IsSuccess)
            cookies.ClearAuthCookies(context.Response);

        return ToResponse(context, result);
    }
}
