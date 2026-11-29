using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace be_rallyhubv2.tests.integration.api;

public class ApiFoundationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
        => await response.Content.ReadFromJsonAsync<JsonElement>();

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_are_healthy(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details_in_vietnamese_by_default()
    {
        var response = await factory.CreateClient().GetAsync("/does-not-exist");
        var problem = await ReadJsonAsync(response);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("Common.RouteNotFound", problem.GetProperty("code").GetString());
        Assert.Equal("Địa chỉ yêu cầu không tồn tại.", problem.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrEmpty(problem.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Accept_language_switches_the_message_to_english()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en");

        var problem = await ReadJsonAsync(await client.GetAsync("/does-not-exist"));

        Assert.Equal("The requested address does not exist.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Correlation_id_from_the_client_is_echoed_and_used_as_trace_id()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/does-not-exist");
        request.Headers.Add("X-Correlation-Id", "abc-123");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal("abc-123", response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("abc-123", (await ReadJsonAsync(response)).GetProperty("traceId").GetString());
    }

    [Fact]
    public async Task Unsafe_correlation_id_is_replaced()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("X-Correlation-Id", "bad id with spaces <script>");

        var response = await factory.CreateClient().SendAsync(request);

        var id = response.Headers.GetValues("X-Correlation-Id").Single();
        Assert.Matches("^[0-9a-f]{32}$", id);
    }

    [Fact]
    public async Task Security_headers_are_present()
    {
        var response = await factory.CreateClient().GetAsync("/health/live");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
    }
}