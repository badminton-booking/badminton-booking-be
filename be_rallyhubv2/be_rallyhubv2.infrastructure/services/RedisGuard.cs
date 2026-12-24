using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace be_rallyhubv2.infrastructure.services;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";
    [Range(1, 100)] public int FailureThreshold { get; init; } = 2;
    [Range(1, 600)] public int BreakSeconds { get; init; } = 30;
    [Range(100, 30000)] public int OperationTimeoutMs { get; init; } = 500;//chờ hỏi cache
    [Range(100, 30000)] public int ConnectTimeoutMs { get; init; } = 1000;//timouet khi kết nối TCP tạo multiplexer
                                                                          //2 request fail th ngắt, mỗi lần ngắn thì ngắt 30s, mỗi lệnh chờ 500ms,
                                                                          //lần connect đầu tiên chờ 1s
}

public sealed class RedisUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

public sealed class RedisGuard
{
    private readonly CircuitBreaker _breaker;
    private readonly TimeSpan _timeout;
    private readonly TimeProvider _time;

    public RedisGuard(IOptions<RedisOptions> options, TimeProvider time, ILogger<RedisGuard> logger)
    {
        var o = options.Value;
        _time = time;
        _timeout = TimeSpan.FromMilliseconds(o.OperationTimeoutMs);
        _breaker = new CircuitBreaker(o.FailureThreshold, TimeSpan.FromSeconds(o.BreakSeconds), time, logger);
    }

    public CircuitState State => _breaker.State;

    public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken ct)
    {
        if (!_breaker.TryEnter())
            throw new RedisUnavailableException("Redis circuit is open");

        try
        {
            var result = await action(ct).WaitAsync(_timeout, _time, ct);
            //hàm có sẵn chời tối đa _timeout thì ném lỗi timeout
            _breaker.OnSuccess();
            return result;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {//chỉ coi người gọi hủy khi chính ct của mình bị hỏi, task bị hủy do tác vụ khac thì xuống catch cuối
            _breaker.OnAbandoned();
            throw;
        }
        catch (Exception e) when (e is RedisException or TimeoutException)
        {//phủ car chết lẫn treo
            _breaker.OnFailure();
            throw new RedisUnavailableException("Redis unavailable", e);
        }
        catch
        {
            _breaker.OnAbandoned();
            throw;
        }
    }

    public Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken ct)
        => ExecuteAsync(async t => { await action(t); return true; }, ct);
}