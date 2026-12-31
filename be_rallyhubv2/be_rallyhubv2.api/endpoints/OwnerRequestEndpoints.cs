using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain;
using be_rallyhubv2.setup;
using Carter;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace be_rallyhubv2.endpoints;

public sealed class OwnerRequestEndpoints : ApiEndpoint, ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = MapApiGroup(app, "OwnerRequests", "owner-requests");

        // Form bắt buộc antiforgery token, dự án đã chống CSRF bằng OriginValidationMiddleware
        group.MapPost("documents", UploadDocument)
            .RequirePermission(PermissionCodes.OwnerRequestCreate)
            .DisableAntiforgery()
            .Produces<UploadOwnerDocumentResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status500InternalServerError);
    }

    private static async Task<IResult> UploadDocument(
        [FromForm] string? type,
        IFormFile? image,
        ISender sender,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        await using var stream = image?.OpenReadStream();
        return ToResponse(context, await sender.Send(new UploadOwnerDocumentCommand(type, stream), cancellationToken));
    }
}
