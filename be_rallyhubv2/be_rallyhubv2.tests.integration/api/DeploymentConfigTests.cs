using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace be_rallyhubv2.tests.integration.api;

//Cấu hình giống lúc deploy: đứng sau proxy của Render, tắt Swagger
public sealed class DeployApiFactory : ApiFactory
{
    protected override Dictionary<string, string> Settings()
    {
        var settings = base.Settings();
        settings["ReverseProxy:TrustForwardedHeaders"] = "true";
        settings["Swagger:Enabled"] = "false";

        return settings;
    }
}


public  class DeploymentConfigTests(ApiFactory local, DeployApiFactory deployed): IClassFixture<ApiFactory>, IClassFixture<DeployApiFactory>
{
    private static ForwardedHeadersOptions ForwardedOptionsOf(ApiFactory factory)
        => factory.Services.GetRequiredService<IOptions<ForwardedHeadersOptions>>().Value;
    
    [Fact]
    public void By_default_only_a_proxy_on_the_same_machine_is_trusted()
    {
        var options = ForwardedOptionsOf(local);

        Assert.NotEmpty(options.KnownProxies);
        Assert.NotEmpty(options.KnownNetworks);
    }

    [Fact]
    public void Behind_a_reverse_proxy_the_forwarded_headers_of_any_proxy_are_trusted()
    {
        var options = ForwardedOptionsOf(deployed);

        Assert.Empty(options.KnownProxies);
        Assert.Empty(options.KnownNetworks);
    }

    [Fact]
    public async Task Swagger_can_be_switched_off_by_configuration()
    {
        var response = await deployed.CreateClient().GetAsync("/swagger/v1/swagger.json");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}