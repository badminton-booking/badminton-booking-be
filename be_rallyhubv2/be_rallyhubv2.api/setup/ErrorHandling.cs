using be_rallyhubv2.application.common;
using be_rallyhubv2.domain;
using FluentValidation.Results;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace be_rallyhubv2.setup;

//lỗi nghiệp vụ là result rồi nên sẽ không đi qua bên này nữa
public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger,
    IHostEnvironment environment): IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException validation => ApiProblem.Validation(context, validation.Errors),
            DomainException domain => ApiProblem.Create(context, StatusCodes.Status400BadRequest, domain.Code),
            ConcurrencyConflictException => ApiProblem.FromError(context, CommonErrors.ConcurrencyConflict),
            BadHttpRequestException bad => ApiProblem.Create(context, bad.StatusCode, CommonErrors.BadRequest.Code),
            _ => Unexpected(context, exception)
        };
        
        context.Response.StatusCode = problem.Status!.Value;
        await context.Response.WriteAsJsonAsync(
            problem, options: null, contentType:  "application/problem+json", cancellationToken) ;
        
        return true;
    }

    private ProblemDetails Unexpected(HttpContext context, Exception exception)
    {
        logger.LogError(exception, "Unhandled exception for {Method} {Path}",
            context.Request.Method, context.Request.Path);
        
        var problem = ApiProblem.Create(context, StatusCodes.Status500InternalServerError, CommonErrors.Unexpected.Code);
        
        if(environment.IsDevelopment())
            problem.Extensions["exception"] = exception.ToString();
        
        return problem;
            
    }
}

public static class ProblemDetailsDefaults
{
    //Bổ sung "code" và thông báo đã dịch cho cac lỗi do ASP.NET tự sinh (401, 403, 404, 429, ....)
    //thằng này là thằng default, nó khác với thằng ApiProblem
    //khác ở chỗ nó sẽ là những lỗi mà ASP.NEt tự sinh, khi gõ sai như url, spam quá nhiều -> nếu thằng ApiProblem mà chưa
        //bắt lại thì thằng này sẽ handle
    public static void Apply(ProblemDetailsContext context)
    {
        var problem = context.ProblemDetails;

        problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;

        if (problem.Extensions.ContainsKey("code"))
            return;

        var error = (problem.Status ?? context.HttpContext.Response.StatusCode) switch
        {
            StatusCodes.Status401Unauthorized => CommonErrors.Unauthorized,
            StatusCodes.Status403Forbidden => CommonErrors.Forbidden,
            StatusCodes.Status404NotFound => CommonErrors.RouteNotFound,
            StatusCodes.Status429TooManyRequests => CommonErrors.RateLimited,
            >= StatusCodes.Status500InternalServerError => CommonErrors.Unexpected,
            _ => CommonErrors.BadRequest
        };
        
        problem.Extensions["code"] = error.Code;
        problem.Detail = ApiProblem.Localize(context.HttpContext, error.Code, error.Args);
    }
}

//nơi định dạng lỗi của tất cả các lỗi

public sealed record FieldError(string Field, string Code, string Message);

public static class ApiProblem
{   //hàm gốc dựng response lỗi | không có Error thì dùng Create
    public static ProblemDetails Create(HttpContext context, int status, string code, params object[] args)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status),
            Detail = Localize(context, code, args)
        };

        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = context.TraceIdentifier;
        
        return problem;
    }
    //hàm lối tắt khi mình đã có object error | dunfh khi có Error
    public static ProblemDetails FromError(HttpContext  context, Error error)
        => Create(context, StatusOf(error.Type), error.Code, error.Args);

    public static ProblemDetails Validation(HttpContext context, IEnumerable<ValidationFailure> failures)
    {
        var problem = FromError(context, CommonErrors.ValidationFailed);
        problem.Extensions["errors"] = failures
            .Select(failures => new FieldError(
                ToCamelCase(failures.PropertyName),
                failures.ErrorCode,
                Localize(context, failures.ErrorCode, Array.Empty<object>(), failures.ErrorMessage)))
            .ToArray();
        
        return problem;
    }
    
    
    public static string Localize(HttpContext context, string code, object[] args, string? fallback = null)
    {
        var localizer = context.RequestServices.GetRequiredService<IStringLocalizer<ErrorMessages>>();
        var message = localizer[code, args];
        
        return message.ResourceNotFound ? fallback ?? code : message.Value;
    }

    public static int StatusOf(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        _ => StatusCodes.Status400BadRequest
    };
    
    private static string ToCamelCase(string propertyPath)
    => string.Join('.', propertyPath.Split('.')
        .Select(part => part.Length == 0 ? part : char.ToLowerInvariant(part[0]) + part[1..]));
}
