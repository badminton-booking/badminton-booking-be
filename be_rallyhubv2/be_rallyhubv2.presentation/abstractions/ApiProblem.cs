using be_rallyhubv2.contract.abstractions.common;
using be_rallyhubv2.contract.abstractions.results;
using be_rallyhubv2.contract.resources;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
namespace be_rallyhubv2.presentation.abstractions;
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