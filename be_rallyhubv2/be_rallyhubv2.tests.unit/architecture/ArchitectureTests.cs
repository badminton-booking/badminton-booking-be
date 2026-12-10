using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.endpoints;
using NetArchTest.Rules;

namespace be_rallyhubv2.tests.unit.architecture;

// Giữ ranh giới giữa các tầng. Gộp còn 4 project nên compiler không tự chặn được nữa.
public class ArchitectureTests
{
    private const string Application = "be_rallyhubv2.application";
    private const string Infrastructure = "be_rallyhubv2.infrastructure";
    private const string Persistence = "be_rallyhubv2.infrastructure.persistence";
    // api có RootNamespace = be_rallyhubv2 nên code của api nằm ở 2 namespace này
    private const string Endpoints = "be_rallyhubv2.endpoints";
    private const string Setup = "be_rallyhubv2.setup";

    [Fact]
    public void Domain_does_not_depend_on_any_other_layer()
    {
        var result = Types.InAssembly(typeof(BaseEntity).Assembly)
            .ShouldNot().HaveDependencyOnAny(Application, Infrastructure, Endpoints, Setup)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
    }

    [Fact]
    public void Application_does_not_depend_on_infrastructure_or_api()
    {
        var result = Types.InAssembly(typeof(Result).Assembly)
            .ShouldNot().HaveDependencyOnAny(Infrastructure, Endpoints, Setup)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
    }

    [Fact]
    public void Endpoints_do_not_use_the_database_directly()
    {
        // Endpoint chỉ gửi command/query qua ISender, không đụng AppDbContext hay repository
        var result = Types.InAssembly(typeof(ApiEndpoint).Assembly)
            .That().ResideInNamespace(Endpoints)
            .ShouldNot().HaveDependencyOn(Persistence)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
    }

    private static string FailingTypes(TestResult result)
        => "Vi phạm: " + string.Join(", ", result.FailingTypeNames ?? Array.Empty<string>());
}
