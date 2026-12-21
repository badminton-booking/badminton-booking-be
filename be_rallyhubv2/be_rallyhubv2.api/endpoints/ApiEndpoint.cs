using be_rallyhubv2.application.common;
using be_rallyhubv2.setup;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace be_rallyhubv2.endpoints;

public abstract class ApiEndpoint//abs base class
{
    //Mọi endpoint nằm dưới /api/v1/<feature>
    protected static RouteGroupBuilder MapApiGroup(IEndpointRouteBuilder app, string name, string route)// app: đối tượng dùng dky routes, name: tên nhóm api, route: phầ đường dẫn của feature
    //RouteGroupBuilder	Đối tượng trả về để tiếp tục đăng ký các Endpoint trong nhóm
        => app.NewVersionedApi(name)
            .MapGroup("/api/v{version:apiVersion}/" + route)
            .HasApiVersion(1);// tạo một nhóm API có chung URL prefix và API version

    protected static IResult ToResponse(HttpContext context, Result result)
        => result.IsSuccess ? Results.NoContent() : ToProblem(context, result);

    protected static IResult ToResponse<T>(HttpContext context, Result<T> result)
        => result.IsSuccess ? Results.Ok(result.Value) : ToProblem(context, result);

    protected static IResult ToProblem(HttpContext context, Result result)
        => Results.Problem(ApiProblem.FromError(context, result.Errors[0]));
}   

//bản chất class này là một base class giúp chuẩn hóa cách đnăg ký route và trả http response cho toàn bộ các nhóm endpoint