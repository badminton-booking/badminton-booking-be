using be_rallyhubv2.application.common;
using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace be_rallyhubv2.infrastructure.services;

//Redis lỗi thì coi như không có cache: Get trả default, Set/Remove bỏ qua. Nơi gọi tự đọc DB
public sealed class RedisCacheService(IDistributedCache cache, RedisGuard guard) : ICacheService
{
    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
    {
        string? json;
        try
        {
            json = await guard.ExecuteAsync(x => cache.GetStringAsync(key, x), cancellationToken);
        }
        catch (RedisUnavailableException)
        {
            return default;
        }

        return json is null ? default : JsonSerializer.Deserialize<T>(json);

    }

    public async Task SetAsync<T>(string key, T value, TimeSpan expiration, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(value);
        var options = new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = expiration };
        //set ttl cho cái key đó 
        try
        {
            await guard.ExecuteAsync(t => cache.SetStringAsync(key, json, options, t), cancellationToken);
        }
        catch (RedisUnavailableException)
        {
            // bỏ qua: lần sau đọc DB lại
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await guard.ExecuteAsync(t => cache.RemoveAsync(key, t), cancellationToken);
        }
        catch (RedisUnavailableException)
        {
            // bỏ qua: key tự hết hạn theo TTL
        }
    }
}