using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.favorites;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;

namespace be_rallyhubv2.endpoints;

//Initial: khi ta bắt đầu code một APII mới thì ta cần biết một số thứ trước để dễ dàng code
//mọi API mới đều sẽ phải có route phù hợp cho nó , chính vì việc ta ta sẽ kế thừa 1 abs class là ApiEndoint 
// => Là một cái khuẩn mẫu cho mọi API

// Vậy ApiEndpoint nó định nghĩa điều gì ?
//Route -> method MapApiGroup > xây dựng 1 cái baseurl chung
// Chuẩn hóa Response và ToProblem

//Ngoài ra ta còn thấy 1 interface đặc biệt đó là ICarterModule
//Như ở Tetpee ta đã quen thuộc việc các api sau khi đi qua pipiline thì được routing dựa trên các attribute khai báo controller và được routing dựa trên 1 prefix định sãn => Controller-Base API (Controller gọi Service)
//CÒn ở class này chúng ta đi theo 1 hướng khác => Minimal Api (ISender(MediatR -> handler))
// Ý nghĩa là thằng Carter , mày lo việc nhận đúng yêu cầu của Client đi còn việc gọi thằng nào xử lý thì để MediatR lo cho mỗi thằng 1 việc .

//Minimal API thuần túy nó k quy định ta phải Route ở đâu, nên dễ dồn hết vào Program. Nhưng có Carter thì nó lại khác, nó cho ta khả năng gôm nhốm các route thành 
//từng class

// Khi khởi động app thì các class có ICarter... sẽ được đăng ký vào DI trước , rồi khi tới Pipiline nó sẽ gọi method addRoute của từng module đó 

public class FavoriteEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = MapApiGroup(app, "Favorites", "favorites")
            .RequirePermission(PermissionCodes.FavoriteFacilityManage);  //định nghĩa một cái base_url chung + yêu cầu phải có quyền nữa

        //GET /api/v1/favorites
        //dùng group chứ k dùng app, vì dùng app là mất luôn base_url và quyền đã khai báo ở trên
        group.MapGet("", List)
            //Produces chỉ để Swagger biết API này trả ra gì, chứ nó k quyết định response
            .Produces<PagedResult<FavoriteFacilityResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        //POST /api/v1/favorites/{facilityId}
        group.MapPost("{facilityId}", Add)
            .Produces(StatusCodes.Status204NoContent) //k phải 201 vì k có gì mới cần trả về (TDD mục 2.3)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        //DELETE /api/v1/favorites/{facilityId}
        group.MapDelete("{facilityId}", Remove)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    //các method của nó, mỗi method chỉ làm 3 việc: nhận tham số, gửi request đi, đổi Result thành HTTP
    private static async Task<IResult> List([AsParameters] PageQuery paging,//lấy giá trị số trang và kích thước từ url đổ vào
        ISender sender,//người gửi yêu cầu đi
        HttpContext context,//lấy toàn bộ thông tin của request
        CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new ListFavoriteFacilityQuery(paging.ToPagination()), cancellationToken));

    private static async Task<IResult> Add(Guid facilityId,//lấy từ {facilityId} trên url, tên phải trùng nhau
        ISender sender,
        HttpContext context,
        CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new AddFavoriteFacilityCommand(facilityId), cancellationToken));

    private static async Task<IResult> Remove(Guid facilityId,
        ISender sender,
        HttpContext context,
        CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new RemoveFavoriteFacilityCommand(facilityId), cancellationToken));
}
