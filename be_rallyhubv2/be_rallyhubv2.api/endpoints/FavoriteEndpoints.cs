using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorite;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;

namespace be_rallyhubv2.endpoints;

//===== PHÂN CÔNG (TDD-FAVORITE-001) =====
//Tâm: GET (List) + DELETE (Remove)  => sửa thân method List, Remove ở dưới
//Huy: POST (Add)                    => sửa thân method Add ở dưới
//Route cả 3 đã đăng ký sẵn trong AddRoutes, nên KHÔNG ai phải sửa AddRoutes => tránh xung đột file
//Mỗi người chỉ sửa method của mình. Method còn lại đang trả 501 (chưa làm) để project vẫn build được
public class FavoriteEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var endpoints = MapApiGroup(app, "Favorites", "favorites")
            .RequirePermission(PermissionCodes.FavoriteFacilityManage);//nó trẩ ra RouteGroupBuilder để có thể tiếp tục ghép tiếp tục hoặc chọn giữ nguyên url
        // => nhìn chung nó như ta đang cấu hình 1 cái đầu chung cho những thằng còn lại tùy biến dùng hơn
        
        //GET   /api/v1/favorities
        endpoints.MapGet("", List);

        //DELETE  /api/v1/favorities/{facilityId}
        endpoints.MapDelete("{facilityId}", Remove);

        //POST    /api/v1/favorites/{facilityId}   (Huy làm)
        endpoints.MapPost("{facilityId}", Add);
    }
    
    //cổng api này thực thi giao tiếp thực hiện 3 việc là add, delete and list
    
    //Mình cần nắm được là mỗi hành động nó sẽ cần những parameter đầu vào là gì để nó có thể thực hiện được hđ đó
    public static async Task<IResult> List([AsParameters]PageQuery paging,//lấy giá trị từ url đổ vào
        ISender sender,//gửi yêu cầu đi
        HttpContext context,//
        CancellationToken cancellationToken)
    =>ToResponse(context, await sender.Send(new ListFavoriteFacilityQuery(paging.ToPagination()), cancellationToken));
                                                    //nhờ việc ToPagination => Map được với class truyền vào query 

    //TÂM 
    public static async Task<IResult> Remove(Guid facilityId, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new RemoveFavoriteFacilityCommand(facilityId), cancellationToken));

    //HUY làm: thay thân bằng sender.Send(new AddFavoriteFacilityCommand(facilityId), ...) giống List. Thêm ISender, HttpContext, CancellationToken vào tham số
    public static Task<IResult> Add(Guid facilityId)
        => Task.FromResult(Results.StatusCode(StatusCodes.Status501NotImplemented));

}