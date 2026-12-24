
using Microsoft.Extensions.Logging;
using ILogger = Microsoft.Extensions.Logging.ILogger;

namespace be_rallyhubv2.infrastructure.services;

public enum CircuitState { Closed, Open, HalfOpen }

public sealed class CircuitBreaker(int failureThreshold, TimeSpan breakDuration, TimeProvider time, ILogger logger)
{
    private readonly object _gate = new();
    //là một object rỗng dùng làm chìa khóa cho lock
    //lock(x): có nghĩa là, chỉ 1 thread được chạy đoạn code này với chìa khóa là x
    //tại một thời điểm
    //cũng là một khóa kĩ thuật để các thread không giẫm lên nhau 
    private CircuitState _state = CircuitState.Closed;
    private int _failures;
    private long _openedAt;

    //là một property, giúp return ra state của circuit
    public CircuitState State
    {
        get { lock (_gate) return _state; }//xin chìa khóa _gate trước khi đọc
    }

    //Quyết định việc cho vào hay không
    public bool TryEnter()
    {
        lock (_gate)
        {
            if (_state == CircuitState.Closed) return true;
            if (_state == CircuitState.HalfOpen) return false;//đã có thử 1 request đang chạy
            if (time.GetElapsedTime(_openedAt) < breakDuration) return false;
            //thời gian _openedAt > breakDuration: từ Open -> HalfOpen: cho 1 request đi vào tử
            _state = CircuitState.HalfOpen;
            logger.LogInformation("Redis circuit half-open, trying one call");
            return true;
        }
    }

    //3 hàm  dưới, nghe báo kết quả sau khi gọi redis
    public void OnSuccess()
    {
        lock (_gate)
        {
            if (_state == CircuitState.Closed)
            {
                _failures = 0;
                return;
            }

            if (_state == CircuitState.HalfOpen)
            {//halfOpen + OnSuccess: tức có nghĩa là lần thử request thành công nên mở ra
                _state = CircuitState.Closed;
                _failures = 0;
                logger.LogInformation("Redis circuit closed");
            }
            //Open: lệnh bắt đầu trớc khi ngắn, về muộn, nên bỏ qua
            /*
             - 08:00:00.000  request A: TryEnter → Closed → true → gửi GET tới Redis (đang chậm)
             - 08:00:00.100  request B..F: lỗi liên tiếp → đủ 5 → OPEN (08:00:00.900)  
             - 08:00:01.200  GET của A cuối cùng trả về OK → OnSuccess()   ← "về muộn":  lúc này _state = Open 
             */
        }
    }

    public void OnFailure()
    {
        lock (_gate)
        {
            if (_state == CircuitState.Open) return;
            if (_state == CircuitState.Closed && ++_failures < failureThreshold) return;

            Open();
        }
    }

    public void OnAbandoned()
    {
        lock (_gate)
        {
            if (_state == CircuitState.HalfOpen) _state = CircuitState.Open;
            //lệnh thử bị hủy, hoặc lỗ không phải của redis: không tính đúng sai, giữ openedAt củ
            //để lần sau thử ngay
        }
    }

    private void Open()
    {
        _state = CircuitState.Open;
        _openedAt = time.GetTimestamp();
        logger.LogWarning("Redis circuit opened for {BreakSeconds}s", breakDuration.TotalSeconds);
    }

}