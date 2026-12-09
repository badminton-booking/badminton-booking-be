using be_rallyhubv2.application.common;
using be_rallyhubv2.setup;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace be_rallyhubv2.endpoints;

public abstract class ApiEndpoint
{
    //Mọi endpoint nằm dưới /api/v1/<feature>
    protected static RouteGroupBuilder MapApiGroup(IEndpointRouteBuilder app, string name, string route)
        => app.NewVersionedApi(name)
            .MapGroup("/api/v{version:apiVersion}/" + route)
            .HasApiVersion(1);
    
    protected static IResult ToResponse(HttpContext context, Result result)
        => result.IsSuccess ? Results.NoContent() : ToProblem(context, result);
    
    protected static IResult ToResponse<T>(HttpContext context, Result<T> result)
        => result.IsSuccess ? Results.Ok(result.Value) : ToProblem(context, result);
    
    protected static IResult ToProblem(HttpContext context, Result result)
        => Results.Problem(ApiProblem.FromError(context, result.Errors[0]));
}