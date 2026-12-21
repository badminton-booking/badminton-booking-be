using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;
using FluentValidation;

namespace be_rallyhubv2.application.features.platform;

public sealed record ListPlatformConfigsQuery(PaginationRequest Pagination, string? Search) : IQuery<PagedResult<PlatformConfigResponse>>;

public sealed class ListPlatformConfigsValidator : AbstractValidator<ListPlatformConfigsQuery>//sử dụng thư viện FluentValidation để định nghĩa các quy tắc kiểm tra 
{
    public ListPlatformConfigsValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(100).WithErrorCode(PlatformErrors.SearchTooLong.Code);
    }
}// việc tạch validation input được tách biệt tahy vì xử lý trong handler

public sealed class ListPlatformConfigsHandler(IConfigRepository configs) : IQueryHandler<ListPlatformConfigsQuery, PagedResult<PlatformConfigResponse>>
{
    public async Task<Result<PagedResult<PlatformConfigResponse>>> Handle(ListPlatformConfigsQuery request, CancellationToken cancellationToken)
    {
        var paging = request.Pagination;
        var search = string.IsNullOrWhiteSpace(request.Search) ? null : request.Search.Trim().ToLowerInvariant();

        var (items, totalCount) =
            await configs.GetPlatformPageAsync(search, paging.Skip, paging.PageSize, cancellationToken);

        var page = new PagedResult<PlatformConfigResponse>(items.Select(ToResponse).ToArray(), paging.Page, paging.PageSize, totalCount);

        return Result<PagedResult<PlatformConfigResponse>>.Success(page);

    }

    private static PlatformConfigResponse ToResponse(Config config)
    {
        return new(config.Key, JsonSerializer.Deserialize<JsonElement>(config.Value), config.UpdatedAt ?? config.CreatedAt);
    }
}