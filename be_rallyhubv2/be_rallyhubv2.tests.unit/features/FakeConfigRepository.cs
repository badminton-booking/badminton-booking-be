using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.repositories;

namespace be_rallyhubv2.tests.unit.features;

internal sealed class FakeConfigRepository : IConfigRepository
{
    public Config Stored { get; } = new() { Key = "platform_fee_percent", Value = "10" };

    public (string? Search, int Skip, int Take) Received { get; private set; }

    public Task<(IReadOnlyList<Config> Items, int TotalCount)> GetPlatformPageAsync(
        string? keyContains, int skip, int take, CancellationToken cancellationToken)
    {
        Received = (keyContains, skip, take);
        IReadOnlyList<Config> items = [Stored];

        return Task.FromResult((items, 21));
    }

    public Task<Config?> GetPlatformByKeyAsync(string key, CancellationToken cancellationToken)
        => Task.FromResult(key == Stored.Key ? Stored : null);

    public Task<Config?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => throw new NotSupportedException();

    public void Add(Config entity) => throw new NotSupportedException();

    public void Remove(Config entity) => throw new NotSupportedException();
}