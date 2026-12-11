using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.platform;

namespace be_rallyhubv2.tests.unit.features;

public class ListPlatformConfigsTests
{
    [Fact]
    public async Task Handler_pages_the_data_and_keeps_the_json_type()
    {
        var repository = new FakeConfigRepository();
        var query = new ListPlatformConfigsQuery(new PaginationRequest { Page = 3, PageSize = 10 }, "  FEE ");

        var result = await new ListPlatformConfigsHandler(repository).Handle(query, CancellationToken.None);

        Assert.Equal(("fee", 20, 10), repository.Received);
        Assert.Equal(3, result.Value.TotalPages);
        Assert.False(result.Value.HasNextPage);
        Assert.Equal(10, Assert.Single(result.Value.Items).Value.GetInt32());
    }

    [Fact]
    public async Task Blank_search_means_no_filter()
    {
        var repository = new FakeConfigRepository();
        var query = new ListPlatformConfigsQuery(new PaginationRequest(), "   ");

        await new ListPlatformConfigsHandler(repository).Handle(query, CancellationToken.None);

        Assert.Null(repository.Received.Search);
    }

    [Fact]
    public void Validator_rejects_a_search_longer_than_100_characters()
    {
        var query = new ListPlatformConfigsQuery(new PaginationRequest(), new string('a', 101));

        var result = new ListPlatformConfigsValidator().Validate(query);

        Assert.Equal("Platform.SearchTooLong", Assert.Single(result.Errors).ErrorCode);
    }
}