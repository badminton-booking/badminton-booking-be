using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.platform;
using be_rallyhubv2.domain;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.infrastructure.persistence.seeding;
using be_rallyhubv2.setup;

namespace be_rallyhubv2.tests.integration.api;

public class PlatformConfigApiTests(AuthApiFactory factory) : IClassFixture<AuthApiFactory>
{
    private const string Url = "/api/v1/platform-configs";

    private async Task<HttpClient> SignedInAsync(string email, string password)
    {
        var client = factory.CreateClient();
        // Trình duyệt gửi Origin với request ghi (CSRF kiểm header này); HttpClient thì không.
        client.DefaultRequestHeaders.Add("Origin", "http://localhost");
        var login = await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();

        return client;
    }

    private Task<HttpClient> AdminAsync() => SignedInAsync(AuthApiFactory.AdminEmail, AuthApiFactory.AdminPassword);

    private async Task<HttpClient> CustomerAsync()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        await factory.AddUserAsync(email, "Password-123456", UserStatus.Verified);

        return await SignedInAsync(email, "Password-123456");
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        Assert.Equal(expected, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string url, HttpStatusCode expected = HttpStatusCode.OK)
        => await JsonAsync(await client.GetAsync(url), expected);

    private static string? Code(JsonElement problem) => problem.GetProperty("code").GetString();

    private static string[] Keys(JsonElement page)
        => page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("key").GetString()!).ToArray();

    [Fact]
    public async Task Admin_gets_the_seeded_configs_sorted_by_key()
    {
        var page = await GetAsync(await AdminAsync(), Url);

        var keys = Keys(page);
        Assert.Equal(6, keys.Length);
        Assert.Equal(keys.Order(StringComparer.Ordinal), keys);
        Assert.Equal(1, page.GetProperty("page").GetInt32());
        Assert.Equal(10, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(6, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(JsonValueKind.Number, page.GetProperty("items")[0].GetProperty("value").ValueKind);
    }

    [Fact]
    public async Task Page_and_page_size_are_read_from_the_query_string()
    {
        var page = await GetAsync(await AdminAsync(), Url + "?page=2&pageSize=4");

        Assert.Equal(2, Keys(page).Length);
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.True(page.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(page.GetProperty("hasNextPage").GetBoolean());
    }

    [Theory]
    [InlineData("?page=0&pageSize=0", 1, 10)]
    [InlineData("?pageSize=5000", 1, 100)]
    [InlineData("?page=2147483647&pageSize=100", int.MaxValue, 100)]
    public async Task Out_of_range_paging_is_corrected_instead_of_failing(string query, int page, int pageSize)
    {
        var result = await GetAsync(await AdminAsync(), Url + query);

        Assert.Equal(page, result.GetProperty("page").GetInt32());
        Assert.Equal(pageSize, result.GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Search_filters_by_key_and_treats_wildcards_as_plain_text()
    {
        var client = await AdminAsync();

        var found = await GetAsync(client, Url + "?search=PERCENT");
        var nothing = await GetAsync(client, Url + "?search=%25");

        Assert.Equal(new[] { "platform_fee_percent" }, Keys(found));
        Assert.Empty(Keys(nothing));
    }

    [Fact]
    public async Task Too_long_search_returns_422_with_the_field_name()
    {
        var problem = await GetAsync(
            await AdminAsync(), Url + "?search=" + new string('a', 101), HttpStatusCode.UnprocessableEntity);

        Assert.Equal("Validation.Failed", Code(problem));
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("search", error.GetProperty("field").GetString());
        Assert.Equal("Platform.SearchTooLong", error.GetProperty("code").GetString());
        //lỗi 422 đến từ field search ới code là Platform.SearchTooLong
    }

    [Fact]
    public async Task A_page_that_is_not_a_number_returns_400()
    {
        var problem = await GetAsync(await AdminAsync(), Url + "?page=abc", HttpStatusCode.BadRequest);

        Assert.Equal("Common.BadRequest", Code(problem));
    }

    [Fact]
    public async Task Admin_updates_a_config()
    {
        var client = await AdminAsync();

        var update = await client.PutAsJsonAsync(Url + "/refund_before_hours", new { value = 48 });

        Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
        var item = (await GetAsync(client, Url + "?search=refund")).GetProperty("items")[0];
        Assert.Equal(48, item.GetProperty("value").GetInt32());
    }

    [Fact]
    public async Task Value_out_of_range_returns_422_with_the_allowed_range()
    {
        var response = await (await AdminAsync()).PutAsJsonAsync(Url + "/platform_fee_percent", new { value = 101 });

        var problem = await JsonAsync(response, HttpStatusCode.UnprocessableEntity);
        Assert.Equal("Platform.ValueOutOfRange", Code(problem));
        Assert.Equal("Giá trị phải từ 0 đến 100.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Missing_value_returns_422()
    {
        var response = await (await AdminAsync()).PutAsJsonAsync(Url + "/platform_fee_percent", new { });

        var problem = await JsonAsync(response, HttpStatusCode.UnprocessableEntity);
        var error = Assert.Single(problem.GetProperty("errors").EnumerateArray());
        Assert.Equal("value", error.GetProperty("field").GetString());
    }

    [Fact]
    public async Task Value_that_is_not_a_whole_number_returns_400()
    {
        var response = await (await AdminAsync()).PutAsJsonAsync(Url + "/platform_fee_percent", new { value = 12.5 });

        Assert.Equal("Common.BadRequest", Code(await JsonAsync(response, HttpStatusCode.BadRequest)));
    }

    [Fact]
    public async Task Unknown_key_returns_404()
    {
        var response = await (await AdminAsync()).PutAsJsonAsync(Url + "/nope", new { value = 1 });

        var problem = await JsonAsync(response, HttpStatusCode.NotFound);
        Assert.Equal("Platform.ConfigNotFound", Code(problem));
    }

    [Fact]
    public async Task Anonymous_caller_is_unauthorized()
    {
        var problem = await GetAsync(factory.CreateClient(), Url, HttpStatusCode.Unauthorized);

        Assert.Equal("Auth.Unauthorized", Code(problem));
    }

    [Fact]
    public async Task Customer_without_the_permission_can_neither_read_nor_write()
    {
        var client = await CustomerAsync();

        var read = await client.GetAsync(Url);
        var write = await client.PutAsJsonAsync(Url + "/platform_fee_percent", new { value = 1 });

        Assert.Equal("Auth.Forbidden", Code(await JsonAsync(read, HttpStatusCode.Forbidden)));
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
    }

    [Fact]
    public async Task Swagger_lists_the_query_parameters()
    {
        var document = await GetAsync(factory.CreateClient(), "/swagger/v1/swagger.json");

        var parameters = document.GetProperty("paths").GetProperty(Url)
            .GetProperty("get").GetProperty("parameters")
            .EnumerateArray().Select(p => p.GetProperty("name").GetString());
        Assert.Equal(new[] { "page", "pageSize", "search" }, parameters);
    }

    [Fact]
    public void Swagger_schema_name_of_a_generic_type_is_readable()
        => Assert.Equal(
            "PagedResultOfPlatformConfigResponse",
            SwaggerSetup.SchemaId(typeof(PagedResult<PlatformConfigResponse>)));

    [Fact]
    public void Every_seeded_config_has_a_validation_range()
        => Assert.Equal(
            ReferenceData.PlatformConfigs.Select(config => config.Key).Order(),
            PlatformConfigRules.Ranges.Keys.Order());
}