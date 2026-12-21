using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.platform;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;

namespace be_rallyhubv2.endpoints;
//Class này giúp ta kết nối về kiến thức carter, apiEndpoint, routing và result pattern vào 1 feature thực tế
public sealed class PlatformEndpoints : ApiEndpoint, ICarterModule//module đăng ký việc dùng carter
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Đặt quyền ở group: mọi endpoint bên dưới đều được bảo vệ, không sợ quên.
        var group = MapApiGroup(app, "PlatformConfigs", "platform-configs")
            .RequirePermission(PermissionCodes.SystemConfigManage);//cơ chế yêu cầu quyền truy cập
        //một URL có prefix

        group.MapGet("", List)//đăng ký get endpoint
            .Produces<PagedResult<PlatformConfigResponse>>()//khai báo metadata rằng endpoint dự kiến trả về HTTP 200 với dữ liệu kieru nhu trên
            .ProducesProblem(StatusCodes.Status401Unauthorized)//khia báo rằng endpoint có thể trả về lỗi http 401 theo định dạng problemdetail
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        //lưu ý : produces() k trực tiếp tạo ra response và k bắt buocj runtime phải trả đúng kiểu đã khai báo

        group.MapPut("{key}", Update)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }//method sẽ được carter gọi trong quá trình đnăg ksy endpoint khi ứng dụng khởi động

    // Endpoint chỉ làm 3 việc: nhận tham số, gửi request, đổi Result thành HTTP.
    //                                      //các tham số được binding theo cấu trúc pagequery
    //[AsParameters] : cho phép nhóm nhiều tham só vào một kiểu dữ liệu chung, thay vì khai báo từng tham số riêng cho method
    private static async Task<IResult> List([AsParameters] PageQuery paging, string? search, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new ListPlatformConfigsQuery(paging.ToPagination(), search), cancellationToken));//xử lý request get
    
    //ISender là một Interface của MediaR

    private static async Task<IResult> Update(string key, UpdatePlatformConfigRequest body, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new UpdatePlatformConfigCommand(key, body.Value), cancellationToken));
}