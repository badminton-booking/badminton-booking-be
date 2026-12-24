using be_rallyhubv2.application.features.favorite;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;

namespace be_rallyhubv2.endpoints;

public sealed class FavoriteEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = MapApiGroup(app, "Favorites", "favorites")
            .RequirePermission(PermissionCodes.FavoriteManage);

        group.MapPost("{facilityId}", Add)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static async Task<IResult> Add(Guid facilityId, ISender sender, HttpContext context, CancellationToken cancellationToken)
        => ToResponse(context, await sender.Send(new AddFavoriteFacilityCommand(facilityId), cancellationToken));
}
