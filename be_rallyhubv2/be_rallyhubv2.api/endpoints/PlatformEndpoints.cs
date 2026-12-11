using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.platform;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;

namespace be_rallyhubv2.endpoints;

public sealed class PlatformEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Đặt quyền ở group: mọi endpoint bên dưới đều được bảo vệ, không sợ quên.
        var group = MapApiGroup(app, "PlatformConfigs", "platform-configs")
            .RequirePermission(PermissionCodes.SystemConfigManage);

        group.MapGet("", List)
            .Produces<PagedResult<PlatformConfigResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPut("{key}", Update)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    // Endpoint chỉ làm 3 việc: nhận tham số, gửi request, đổi Result thành HTTP.
    private static async Task<IResult> List([AsParameters] PageQuery paging, string? search, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new ListPlatformConfigsQuery(paging.ToPagination(), search), cancellationToken));

    private static async Task<IResult> Update(string key, UpdatePlatformConfigRequest body, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new UpdatePlatformConfigCommand(key, body.Value), cancellationToken));
}