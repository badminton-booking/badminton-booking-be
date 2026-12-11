using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.platform;

namespace be_rallyhubv2.tests.unit.features;

public class UpdatePlatformConfigTests
{
    private readonly FakeConfigRepository _repository = new();

    private Task<Result> HandleAsync(string key, int value)
        => new UpdatePlatformConfigHandler(_repository)
            .Handle(new UpdatePlatformConfigCommand(key, value), CancellationToken.None);

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public async Task Value_inside_the_range_changes_the_config(int value)
    {
        var result = await HandleAsync("platform_fee_percent", value);

        Assert.True(result.IsSuccess);
        Assert.Equal(value.ToString(), _repository.Stored.Value);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public async Task Value_outside_the_range_is_rejected(int value)
    {
        var result = await HandleAsync("platform_fee_percent", value);

        var error = Assert.Single(result.Errors);
        Assert.Equal("Platform.ValueOutOfRange", error.Code);
        Assert.Equal(new object[] { 0, 100 }, error.Args);
        Assert.Equal("10", _repository.Stored.Value);
    }

    [Theory]
    [InlineData("unknown_key")]          // không có trong luật
    [InlineData("payment_hold_minutes")] // có luật nhưng database không có dòng
    public async Task Missing_config_is_not_found(string key)
    {
        var result = await HandleAsync(key, 10);

        Assert.Equal("Platform.ConfigNotFound", Assert.Single(result.Errors).Code);
    }

    [Fact]
    public void Validator_requires_a_value()
    {
        var result = new UpdatePlatformConfigValidator()
            .Validate(new UpdatePlatformConfigCommand("platform_fee_percent", null));

        Assert.Equal("Platform.ValueRequired", Assert.Single(result.Errors).ErrorCode);
    }
}