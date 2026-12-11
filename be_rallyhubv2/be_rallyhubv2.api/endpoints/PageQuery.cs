using be_rallyhubv2.application.common;
using Microsoft.AspNetCore.Mvc;

namespace be_rallyhubv2.endpoints;

public sealed record PageQuery(
    [FromQuery(Name = "page")] int? Page,
    [FromQuery(Name = "pageSize")] int? PageSize)
{
    public PaginationRequest ToPagination() => new()
    {
        Page = Page ?? 1,
        PageSize = PageSize ?? PaginationRequest.DefaultPageSize,
    };
}