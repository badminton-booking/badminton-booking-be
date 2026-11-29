using be_rallyhubv2.contract.abstractions.common;
using be_rallyhubv2.presentation.abstractions;

namespace be_rallyhubv2.startup;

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