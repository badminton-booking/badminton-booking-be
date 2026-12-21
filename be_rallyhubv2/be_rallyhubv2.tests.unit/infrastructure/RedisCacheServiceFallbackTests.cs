using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.repositories;
using be_rallyhubv2.infrastructure.services;
using be_rallyhubv2.tests.unit.behaviors;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace be_rallyhubv2.tests.unit.infrastructure;

// Redis giả luôn chết, đếm số lần bị gọi
public sealed class DownDistributedCache : IDistributedCache
{
    public int Calls;

    private Exception Down()
    {
        Interlocked.Increment(ref Calls);
        return new RedisConnectionException(ConnectionFailureType.UnableToConnect, "down");
    }

    public byte[]? Get(string key) => throw Down();
    public Task<byte[]?> GetAsync(string key, CancellationToken token = default) => throw Down();
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options) => throw Down();
    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) => throw Down();
    public void Refresh(string key) => throw Down();
    public Task RefreshAsync(string key, CancellationToken token = default) => throw Down();
    public void Remove(string key) => throw Down();
    public Task RemoveAsync(string key, CancellationToken token = default) => throw Down();
}

public sealed class FixedPermissionRepository : IPermissionRepository
{
    private static readonly IReadOnlyList<string> Codes = ["system_config.manage"];
    public Task<IReadOnlyList<string>> GetCodeByUserIdAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(Codes);
    public Task<IReadOnlyList<string>> GetCodeByRoleIdAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken) => Task.FromResult(Codes);
}

public class RedisCacheServiceFallbackTests
{
    private readonly DownDistributedCache _redis = new();
    private readonly RedisCacheService _cache;

    public RedisCacheServiceFallbackTests()
    {
        var guard = new RedisGuard(Options.Create(new RedisOptions()), new ManualTimeProvider(), new ListLogger<RedisGuard>());
        _cache = new RedisCacheService(_redis, guard);
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T13")]
    public async Task Cache_swallows_redis_errors_and_stops_calling_after_the_circuit_opens()
    {
        for (var i = 0; i < 3; i++) Assert.Null(await _cache.GetAsync<string>("k", default));
        for (var i = 0; i < 2; i++) await _cache.SetAsync("k", "v", TimeSpan.FromMinutes(1), default);
        for (var i = 0; i < 2; i++) await _cache.RemoveAsync("k", default);

        Assert.Equal(2, _redis.Calls);   // 2 lệnh Remove cuối bị bộ ngắt chặn
    }

    [Fact, Trait("Spec", "TDD-PLATFORM-001/T14")]
    public async Task Permission_check_reads_database_and_circuit_opens_on_the_first_request()
    {
        var permissions = new PermissionService(new FixedPermissionRepository(), _cache);
        var callsAfterEachRequest = new List<int>();

        for (var request = 0; request < 4; request++)
        {
            Assert.Equal(["system_config.manage"], await permissions.GetPermissionsAsync(Guid.NewGuid(), default));
            callsAfterEachRequest.Add(_redis.Calls);
        }

        // Ngưỡng 2: request 1 hỏi Redis 2 lần (Get, Set) đều lỗi nên ngắt, các request sau không chạm Redis
        Assert.Equal([2, 2, 2, 2], callsAfterEachRequest);
    }
}