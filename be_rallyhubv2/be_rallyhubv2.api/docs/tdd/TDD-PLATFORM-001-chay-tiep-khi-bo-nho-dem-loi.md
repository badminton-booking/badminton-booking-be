---
id: TDD-PLATFORM-001
story: US-PLATFORM-001
status: approved
author: kelangthang
reviewer: kelangthang
version: 1
updated: 2026-12-16
---

# TDD-PLATFORM-001: Ứng dụng vẫn chạy khi bộ nhớ đệm gặp sự cố

## 1. Context & Goals

### 1.1 Problem

Hiện trạng code (nhánh `develop`):

- `infrastructure/services/RedisCacheService.cs` gọi thẳng `IDistributedCache`, không bắt lỗi. Redis lỗi thì `PermissionService.GetPermissionsAsync` ném lỗi. Vì vậy mọi API có `.RequirePermission(...)` trả 500 "Đã có lỗi xảy ra." (hiện có `/api/v1/platform-configs`).
- `infrastructure/DependencyInjection.cs` đăng ký `AddStackExchangeRedisCache` chỉ với chuỗi kết nối, nên mọi thông số dùng mặc định của StackExchange.Redis:
  - `abortConnect=true`: không kết nối được lúc đầu thì ném lỗi.
  - `connectTimeout` 5 giây.
  - Mất kết nối thì lệnh xếp hàng chờ.
- `api/setup/HealthChecks.cs`: `RedisHealthCheck` trả `Unhealthy` khi Redis lỗi, nên `/health/ready` trả 503 và bước kiểm sau triển khai thất bại.

US-PLATFORM-001 yêu cầu:
- Redis lỗi thì app chạy tiếp bằng dữ liệu gốc (R1, R2).
- Tạm ngắt sau 5 lần hỏi lỗi liên tiếp (R3–R6).
- Tự hồi phục (R7), khởi động được khi Redis chết (R8).
- `/health/ready` trả `Degraded` (R9), ghi log khi đổi trạng thái (R10), thông số cấu hình được (R11).

### 1.2 Goals

- Mọi lệnh Redis của `ICacheService` đi qua một bộ ngắt (circuit breaker) tự viết, có giới hạn thời gian mỗi lệnh.
- `ICacheService` nuốt lỗi Redis: Get trả `default`, Set và Remove bỏ qua. Nơi gọi (`PermissionService`, `CachingBehavior`) giữ nguyên code.
- Dùng một `IConnectionMultiplexer` chung cho cả app, cấu hình `AbortOnConnectFail=false`, `BacklogPolicy.FailFast` và các giới hạn thời gian.
- `/health/ready` trả 200 `Degraded` khi chỉ Redis lỗi.
- 4 thông số (`Redis:*`) cấu hình được, sai khoảng thì app không khởi động.

### 1.3 Non-goals

- Gửi cảnh báo (email, Slack). Chạy Redis dự phòng (Sentinel, replica). Metrics lên bảng theo dõi.
- Mã xác thực email (US-IDENTITY-001): thuộc TDD-IDENTITY-001. TDD đó sẽ dùng chung `IConnectionMultiplexer` và `RedisGuard` của TDD này.
- Truyền tín hiệu hủy vào bước kiểm quyền (`Auth.cs`, US D8).
- Chống ghi lặp M2 khi Redis tự nối lại thất bại nhiều lần (US D9).
- Dùng Polly hoặc thư viện resilience khác (US D6).
- Giới hạn request theo IP (không dùng Redis).

## 2. Architecture

### 2.1 File tạo mới / sửa

| Project | File | Tạo / Sửa | Nội dung |
| --- | --- | --- | --- |
| infrastructure | `services/CircuitBreaker.cs` | Tạo | `CircuitState` (enum) và `CircuitBreaker`: class thuần, không phụ thuộc Redis |
| infrastructure | `services/RedisGuard.cs` | Tạo | `RedisOptions`, `RedisUnavailableException`, `RedisGuard` (bộ ngắt, giới hạn thời gian, phân loại lỗi) |
| infrastructure | `services/RedisCacheService.cs` | Sửa | Mọi lệnh đi qua `RedisGuard`, bắt `RedisUnavailableException`. Bỏ `using Newtonsoft.Json` thừa |
| infrastructure | `DependencyInjection.cs` | Sửa | Thêm `public static IServiceCollection AddRedis(this IServiceCollection services, string connectionString)`. `AddInfrastructure` gọi hàm này thay cho đoạn Redis cũ |
| api | `setup/HealthChecks.cs` | Sửa | `RedisHealthCheck` dùng `IConnectionMultiplexer.GetDatabase().PingAsync()`. Lỗi thì `Degraded`. Sửa chú thích ở `MapApiHealthChecks` |
| api | `appsettings.json`, `appsettings.Example.json` | Sửa | Thêm mục `"Redis"` với 4 giá trị mặc định (mục 2.3) |
| tests.unit | `infrastructure/CircuitBreakerTests.cs` | Tạo | T01–T08 |
| tests.unit | `infrastructure/RedisGuardTests.cs` | Tạo | T09–T12 |
| tests.unit | `infrastructure/RedisCacheServiceFallbackTests.cs` | Tạo | T13–T14 |
| tests.unit | `infrastructure/InfrastructureRegistrationTests.cs` | Sửa | T15–T16 |
| tests.integration | `infrastructure/RedisCacheServiceTests.cs` | Sửa | `RedisFixture` dùng `AddRedis` (T17) |
| tests.integration | `infrastructure/RedisOutageTests.cs` | Tạo | T18–T20, container Redis riêng |
| tests.integration | `api/ApiFactory.cs` | Sửa | `_redis` → `protected RedisContainer Redis`, `_postgres` → `protected PostgreSqlContainer Postgres`, để factory con dừng được container |
| tests.integration | `api/RedisOutageApiTests.cs` | Tạo | T21–T24. Mỗi tình huống một factory riêng kế thừa `AuthApiFactory` |

Không sửa `PermissionService`, `CachingBehavior`, `Ports.cs` (`ICacheService` giữ chữ ký) và `Program.cs`. Không thêm package: `StackExchange.Redis` 2.7.27 đã đi kèm `Microsoft.Extensions.Caching.StackExchangeRedis` 8.0.11. Không có mã lỗi mới nên không sửa `.resx`.

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE[Frontend] -->|HTTP + cookie| AU[PermissionAuthorizationHandler]
    AU --> PS[PermissionService]
    PS -->|Get / Set| CS[RedisCacheService]
    CS --> G[RedisGuard]
    G --> CB{CircuitBreaker.TryEnter}
    CB -->|false| X[RedisUnavailableException → CS trả default / bỏ qua]
    CB -->|true| DC[IDistributedCache] --> MX[IConnectionMultiplexer] --> RD[(Redis)]
    PS -->|cache trống| R[PermissionRepository] --> DB[(PostgreSQL)]
    HC[RedisHealthCheck] -->|PING, không qua breaker| MX
```

### 2.3 Ghi chú thiết kế

- **Bộ ngắt tự viết** (US D6), là một instance cho cả app (singleton `RedisGuard`).
  - Mọi thay đổi trạng thái nằm trong `lock (_gate)`: số lệnh ít, nên `lock` dễ làm đúng hơn `Interlocked`.
  - Đo thời gian bằng `TimeProvider.GetTimestamp()` và `GetElapsedTime(_openedAt)`, nên test giả giờ được bằng `ManualTimeProvider` (`tests.unit/behaviors/TestSupport.cs`).
- **Đếm theo lần hỏi** (US D7): mỗi lần gọi `RedisGuard.ExecuteAsync` là 1 lần hỏi. `PermissionService` gọi Get rồi Set, nên mỗi request kiểm quyền hỏi 2 lần.
- **Phân loại lỗi trong `RedisGuard.ExecuteAsync`:**

  | Ngoại lệ | Xử lý của bộ ngắt | Ném ra |
  | --- | --- | --- |
  | `RedisException` (gồm `RedisConnectionException`), `TimeoutException` (gồm `RedisTimeoutException`) | `OnFailure()` | `RedisUnavailableException` |
  | `OperationCanceledException` khi `ct.IsCancellationRequested` (người gọi hủy) | `OnAbandoned()` | Ném lại lỗi gốc |
  | Lỗi khác (ví dụ `JsonException`) | `OnAbandoned()` | Ném lại lỗi gốc, vì không phải lỗi Redis |

  `RedisUnavailableException` nằm ở infrastructure, không lộ ra application. Nó không phải lỗi nghiệp vụ, nên không dùng `Result`.
- **Giới hạn thời gian:** đặt 2 lớp.
  - `AsyncTimeout` và `SyncTimeout` của Redis bằng `OperationTimeoutMs`.
  - `action(ct).WaitAsync(timeout, time, ct)` (.NET 8), phòng khi giới hạn của Redis không kích hoạt.
- **Cấu hình multiplexer** (`AddRedis`):
  - `ConfigurationOptions.Parse(connectionString)`, rồi đặt:
    - `AbortOnConnectFail = false` (R8);
    - `ConnectTimeout = ConnectTimeoutMs`;
    - `AsyncTimeout` và `SyncTimeout` bằng `OperationTimeoutMs`;
    - `BacklogPolicy = BacklogPolicy.FailFast` (US D10): mất kết nối thì từ chối ngay, không xếp hàng.
  - Multiplexer được tạo **lười**, khi lần đầu resolve `IConnectionMultiplexer`. Nhờ vậy app khởi động không cần Redis.
  - `IDistributedCache` dùng chung multiplexer qua `RedisCacheOptions.ConnectionMultiplexerFactory`. Giữ `InstanceName = "rallyhub:"` để key trong Redis không đổi.
- **Thông số** (`RedisOptions`, section `Redis`), đăng ký bằng `AddValidatedOptions<RedisOptions>` có sẵn (`ValidateDataAnnotations` + `ValidateOnStart`), nên sai khoảng thì app không khởi động (R11, M7):

  | Thuộc tính | Mặc định | Khoảng (`[Range]`) |
  | --- | --- | --- |
  | `FailureThreshold` | 5 | 1–100 |
  | `BreakSeconds` | 30 | 1–600 |
  | `OperationTimeoutMs` | 1000 | 100–30000 |
  | `ConnectTimeoutMs` | 2000 | 100–30000 |

- **Health check:** `RedisHealthCheck` gọi `PING` thẳng trên multiplexer, không qua bộ ngắt, để luôn đo đúng trạng thái thật.
  - `MapHealthChecks` mặc định trả 200 cho `Healthy` và `Degraded`, 503 cho `Unhealthy`.
  - Body là tên trạng thái tổng (`Healthy`, `Degraded`, `Unhealthy`), giống writer mặc định đang dùng.
- **Log** (`ILogger<RedisGuard>`, Serilog). Nội dung là message template tiếng Anh, theo kiểu câu trong health check hiện có:

  | US | Mức | Template | Nơi ghi |
  | --- | --- | --- | --- |
  | M2 | Warning | `Redis connection failed: {FailureType} {EndPoint}` | Sự kiện `ConnectionFailed` của multiplexer |
  | M3 | Warning | `Redis circuit opened for {BreakSeconds}s` | `CircuitBreaker`: Closed→Open, HalfOpen→Open |
  | M4 | Information | `Redis circuit half-open, trying one call` | `CircuitBreaker`: Open→HalfOpen |
  | M5 | Information | `Redis connection restored: {EndPoint}` | Sự kiện `ConnectionRestored` của multiplexer |
  | M6 | Information | `Redis circuit closed` | `CircuitBreaker`: HalfOpen→Closed |

  `TryEnter` trả `false` thì không ghi log (R10).

## 3. Data Model

Không áp dụng: không đụng database (US `touches_db: false`). Chỉ đọc bảng quyền có sẵn qua `IPermissionRepository`, không sửa entity.

### 3.1 Entity / bảng

Không áp dụng: không có entity hay bảng mới hoặc sửa.

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc | Database (tên constraint/index) | Hay handler kiểm |
| --- | --- | --- |
| 4 thông số `Redis:*` trong khoảng | Không áp dụng | `[Range]` trên `RedisOptions` + `ValidateOnStart` |
| Chỉ 1 lần thử khi HalfOpen | Không áp dụng | `lock` trong `CircuitBreaker.TryEnter` |

### 3.3 Migration

- Có migration: **Không**.
- Ràng buộc viết SQL thô: không có.

## 4. State Diagram

Trạng thái `CircuitBreaker` (US mục 4: Bình thường = Closed, Tạm ngắt = Open, Đang thử = HalfOpen):

```mermaid
stateDiagram-v2
    [*] --> Closed
    Closed --> Closed: OnSuccess (đếm lỗi về 0)
    Closed --> Open: OnFailure lần thứ FailureThreshold liên tiếp / M3
    Open --> Open: TryEnter trước BreakSeconds → false, không log
    Open --> HalfOpen: TryEnter sau BreakSeconds → true / M4
    HalfOpen --> Closed: OnSuccess / M6
    HalfOpen --> Open: OnFailure (đặt lại _openedAt) / M3
    HalfOpen --> Open: OnAbandoned (giữ _openedAt, lần TryEnter sau được thử ngay)
```

| Hàm | Closed | Open | HalfOpen |
| --- | --- | --- | --- |
| `TryEnter()` | `true` | Chưa đủ `BreakSeconds`: `false`. Đủ: chuyển HalfOpen, log M4, `true` | `false` (lần thử đang chạy) |
| `OnSuccess()` | Đếm lỗi về 0 | Bỏ qua (lệnh cũ trả về muộn) | Chuyển Closed, đếm lỗi về 0, log M6 |
| `OnFailure()` | Đếm lỗi +1. Đủ ngưỡng thì chuyển Open, ghi `_openedAt`, log M3 | Bỏ qua | Chuyển Open, ghi `_openedAt` mới, log M3 |
| `OnAbandoned()` | Không làm gì | Không làm gì | Về Open, giữ `_openedAt` |

Property `State` (kiểu `CircuitState`) cho test đọc. `RedisGuard` có `public CircuitState State => _breaker.State`.

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | `RedisCacheService` | Bắt `RedisUnavailableException`: Get trả `default`, Set/Remove bỏ qua. `PermissionService` thấy cache trống thì đọc DB như hiện có | Không có mã lỗi (người dùng không thấy lỗi) |
| R2 | `AddRedis` + `RedisGuard` | `AsyncTimeout` và `WaitAsync` bằng `OperationTimeoutMs`. `BacklogPolicy.FailFast` để Redis chết hẳn thì từ chối ngay. Mỗi `ExecuteAsync` là 1 lần hỏi | Không có (tính 1 lỗi cho bộ ngắt) |
| R3 | `CircuitBreaker.OnFailure` / `OnSuccess` | Đếm lỗi liên tiếp, đủ `FailureThreshold` thì Open. `OnSuccess` ở Closed đưa số đếm về 0 | Không có |
| R4 | `CircuitBreaker.TryEnter` + `RedisGuard` | Open và chưa đủ `BreakSeconds` thì `TryEnter` trả `false`, guard ném `RedisUnavailableException` ngay, không gọi Redis | Không có |
| R5 | `CircuitBreaker.TryEnter` | Đủ `BreakSeconds` thì lần `TryEnter` đầu chuyển HalfOpen và trả `true`, các lần sau trả `false` tới khi có kết quả. Có `lock` | Không có |
| R6 | `RedisGuard` + `CircuitBreaker.OnAbandoned` | Người gọi hủy (`ct`) hoặc lỗi không phải Redis thì `OnAbandoned`: về Open, giữ `_openedAt`, nên lần sau được thử ngay | Không có |
| R7 | Multiplexer tự nối lại + `CircuitBreaker` | StackExchange.Redis tự nối lại ở nền. Lần thử HalfOpen thành công thì Closed | Không có |
| R8 | `AddRedis` | `AbortOnConnectFail = false`, `ConnectTimeout = ConnectTimeoutMs`, multiplexer tạo lười | Không có |
| R9 | `RedisHealthCheck` | `PING` lỗi thì `HealthCheckResult.Degraded(...)`. `PostgresHealthCheck` giữ nguyên (`Unhealthy` → 503) | 200 `Degraded` / 503 `Unhealthy` |
| R10 | `CircuitBreaker` + sự kiện multiplexer trong `AddRedis` | Chỉ log khi đổi trạng thái (M3, M4, M6) và khi có sự kiện kết nối (M2, M5). `TryEnter` trả `false` không log | Không có |
| R11 | `RedisOptions` + `AddValidatedOptions` | `[Range]` + `ValidateOnStart`. Đọc 1 lần khi tạo `RedisGuard` và multiplexer (singleton), nên đổi cấu hình cần khởi động lại | `OptionsValidationException` lúc khởi động (M7) |

## 6. Internal API

### 6.1 Danh sách endpoint

Không thêm endpoint. Hai endpoint có sẵn thay đổi hành vi khi Redis lỗi:

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| GET | `/api/v1/platform-configs` | `.RequirePermission(PermissionCodes.SystemConfigManage)` (có sẵn) | Đại diện cho mọi API có kiểm quyền: vẫn trả đúng khi Redis lỗi | AC-01, AC-02, AC-03, AC-04, AC-05, AC-06, AC-07, AC-08, AC-10, AC-11 |
| GET | `/health/ready` | Công khai (có sẵn, `.AllowAnonymous()`): hệ thống triển khai gọi không có cookie | Báo `Degraded` khi chỉ Redis lỗi | AC-09 |

AC-03, AC-07 và AC-11 xảy ra trong lúc gọi API này nhưng được kiểm ở tầng bộ ngắt (T02, T05, T11, T12, T16), vì US ghi chỉ kiểm bằng test tự động hoặc kiểm bằng cấu hình.

Quy ước chung (giữ nguyên cho mọi tính năng):

- Thành công có dữ liệu: **200** trả thẳng object (không bọc). Thành công không dữ liệu: **204**.
- Danh sách: `?page=&pageSize=` (mặc định 10, tối đa 100), trả `PagedResult<T>`.
- Lỗi: `ProblemDetails` có `code`, `traceId`; lỗi validate thêm `errors[]`.
- JSON camelCase.
- Đăng nhập bằng cookie HttpOnly.

### 6.2 Chi tiết từng API

#### GET /api/v1/platform-configs

**Mục đích:** Không đổi hợp đồng API. Chỉ đổi hành vi khi Redis lỗi: bước kiểm quyền đọc thẳng DB thay vì trả 500. **AC:** AC-01–AC-08, AC-10, AC-11. **Quy tắc:** R1–R8, R10, R11.

**Quyền:** `PermissionCodes.SystemConfigManage` (đặt ở group, có sẵn).

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| query | `page`, `pageSize` | int | Không | Như hiện có |
| query | `search` | string | Không | Như hiện có |

```json
{}
```

**Validation:** không đổi (như `ListPlatformConfigsQuery` hiện có).

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `page`, `pageSize` | Như hiện có | `Validation.Failed` |

**Xử lý**

1. `PermissionAuthorizationHandler` gọi `PermissionService.HasPermissionAsync(userId, code, CancellationToken.None)`.
2. `PermissionService` gọi `cache.GetAsync<string[]>("permissions:{userId}")` (lần hỏi 1). `RedisCacheService` gọi qua `RedisGuard`. Nếu bộ ngắt chặn, Redis lỗi hoặc quá `OperationTimeoutMs`, thì trả `null`.
3. Cache trống thì đọc quyền từ DB (`IPermissionRepository`).
4. `cache.SetAsync(...)` (lần hỏi 2). Lỗi thì bỏ qua.
5. Đủ quyền thì chạy `ListPlatformConfigsQuery` như hiện có. Không ghi gì vào DB.

**Response 200**

```json
{
  "items": [{ "key": "payment_hold_minutes", "value": 15, "updatedAt": "2026-12-16T01:00:00+00:00" }],
  "page": 1,
  "pageSize": 10,
  "totalCount": 6,
  "totalPages": 1
}
```

(Như hiện có, `PagedResult<PlatformConfigResponse>`.)

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 401 | (mặc định) | Chưa đăng nhập |
| 403 | (mặc định) | Thiếu quyền |
| 422 | `Validation.Failed` | Tham số phân trang sai (như hiện có) |

Redis lỗi **không** còn sinh 500 `Common.Unexpected`.

Ví dụ lỗi:

```json
{
  "title": "Forbidden",
  "status": 403,
  "detail": "Bạn không có quyền thực hiện thao tác này.",
  "code": "Auth.Forbidden",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant A as PermissionAuthorizationHandler
    participant PS as PermissionService
    participant CS as RedisCacheService
    participant G as RedisGuard
    participant RD as Redis
    participant DB as PostgreSQL
    C->>A: GET /api/v1/platform-configs
    A->>PS: HasPermissionAsync
    PS->>CS: GetAsync(permissions:{userId})
    CS->>G: ExecuteAsync
    alt bộ ngắt Open
        G-->>CS: RedisUnavailableException (ngay)
        CS-->>PS: null
    else Closed hoặc lần thử HalfOpen
        G->>RD: GET (tối đa OperationTimeoutMs)
        alt Redis lỗi / quá hạn
            G->>G: OnFailure (đủ ngưỡng → Open, M3)
            G-->>CS: RedisUnavailableException
            CS-->>PS: null
        else có dữ liệu
            G->>G: OnSuccess
            CS-->>PS: string[]
        end
    end
    opt cache trống
        PS->>DB: đọc quyền
        PS->>CS: SetAsync (lỗi thì bỏ qua)
    end
    A-->>C: đủ quyền → chạy query → 200 PagedResult
```

#### GET /health/ready

**Mục đích:** Báo sẵn sàng. Redis lỗi thì 200 `Degraded`; PostgreSQL lỗi thì 503 như hiện có. **AC:** AC-09. **Quy tắc:** R9.

**Quyền:** công khai (`.AllowAnonymous()` có sẵn), vì hệ thống triển khai gọi không có cookie. Đã `.DisableRateLimiting()`.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| Không có | | | | |

```json
{}
```

**Validation:** không có.

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| Không có | | |

**Xử lý**

1. Chạy các check có tag `ready`: `postgres` và `redis`.
2. `PostgresHealthCheck`: không đổi (`CanConnectAsync` sai thì `Unhealthy`).
3. `RedisHealthCheck`: `PingAsync()` trên `IConnectionMultiplexer`, không qua bộ ngắt. Thành công thì `Healthy("PING {ms} ms")`. Ném lỗi thì `Degraded("Can't reach Redis, app is running on database only", e)`.
4. Trạng thái tổng là trạng thái xấu nhất. `Healthy` và `Degraded` trả 200, `Unhealthy` trả 503.

**Response 200** (body text thuần, writer mặc định):

```text
Degraded
```

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 503 | Không có (body `Unhealthy`) | PostgreSQL không kết nối được (như hiện có) |

Ví dụ lỗi:

```text
Unhealthy
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Render / deploy.yml
    participant H as HealthCheckMiddleware
    participant PG as PostgresHealthCheck
    participant RH as RedisHealthCheck
    participant MX as IConnectionMultiplexer
    C->>H: GET /health/ready
    H->>PG: CheckHealthAsync
    PG-->>H: Healthy / Unhealthy
    H->>RH: CheckHealthAsync
    RH->>MX: PingAsync
    alt PING lỗi
        RH-->>H: Degraded
    else PING được
        RH-->>H: Healthy
    end
    alt có Unhealthy
        H-->>C: 503 "Unhealthy"
    else có Degraded
        H-->>C: 200 "Degraded"
    else
        H-->>C: 200 "Healthy"
    end
```

## 7. Activity Diagram

`RedisGuard.ExecuteAsync`:

```mermaid
flowchart TD
    S[ExecuteAsync] --> T{breaker.TryEnter}
    T -->|false| U[ném RedisUnavailableException]
    T -->|true| A["await action(ct).WaitAsync(OperationTimeoutMs, time, ct)"]
    A -->|xong| OK[OnSuccess → trả kết quả]
    A -->|OperationCanceledException và ct đã hủy| AB1[OnAbandoned → ném lại]
    A -->|RedisException / TimeoutException| F[OnFailure → ném RedisUnavailableException]
    A -->|lỗi khác| AB2[OnAbandoned → ném lại]
```

`RedisCacheService` chỉ bắt `RedisUnavailableException`. Lỗi khác (ví dụ JSON hỏng) vẫn bay lên như hiện có.

## 8. Error Codes

Không áp dụng: không có mã lỗi mới. Người dùng không thấy lỗi mới (US R1). M1 là body của `/health/ready` (mục 6.2). M2–M6 là log (mục 2.3). M7 là `OptionsValidationException` lúc khởi động, như các options khác.

| Code | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`) | Tiếng Anh (`ErrorMessages.resx`) | Thông báo US | API |
| --- | --- | --- | --- | --- | --- |
| Không có | | | | | |

## 9. Concurrency & Transaction

Không có transaction mới, vì không ghi DB. Rủi ro đồng thời chỉ nằm ở trạng thái bộ ngắt:

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| Nhiều request cùng lúc khi hết `BreakSeconds` (US mục 9, AC-06) | `lock (_gate)` trong `TryEnter`: chỉ lần đầu chuyển HalfOpen và trả `true` | 1 request thử Redis, các request khác đi thẳng DB; tất cả trả đúng |
| Nhiều request cùng lỗi khi đang Closed | `OnFailure` trong `lock`, đếm đúng | Đủ ngưỡng thì Open đúng 1 lần, M3 ghi 1 lần |
| Lệnh bắt đầu trước khi Open, trả về thành công muộn | `OnSuccess` ở Open bị bỏ qua | Vẫn tạm ngắt đủ thời gian |
| Bấm tải lại nhiều lần khi Open | `TryEnter` trả `false`, không log | Mỗi request đi thẳng DB, không chờ |
| Nhiều request đầu tiên cùng resolve multiplexer | DI singleton tự khóa, chỉ `Connect` 1 lần | Các request này chờ tối đa `ConnectTimeoutMs` |
| Nhiều bản app | Mỗi bản một bộ ngắt riêng | Chấp nhận (US mục 9, hiện chạy 1 bản) |

## 10. Test Plan

Unit đặt ở `be_rallyhubv2.tests.unit/infrastructure/` và dùng lại `ManualTimeProvider` và `ListLogger<T>` (`behaviors/TestSupport.cs`). Integration cần Docker. Mỗi test gắn `[Trait("Spec", "TDD-PLATFORM-001/Txx")]`. "M3 có trong log" nghĩa là `ListLogger.Entries` có dòng đúng mức và template ở mục 2.3.

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-02, R3 | Unit | `CircuitBreaker(threshold 5, break 30s)` | `OnFailure` 4 lần, rồi lần thứ 5 | Sau 4 lần: `State = Closed`, `TryEnter` true. Sau lần 5: `State = Open`, `TryEnter` false, log có 1 dòng M3 (Warning) |
| T02 | AC-03, R3 | Unit | Breaker threshold 5 | `OnFailure`×4, `OnSuccess`, `OnFailure`×4 | `State = Closed`, log không có M3 |
| T03 | R4, R5 | Unit | Breaker Open lúc t=0 | `Advance(29s)` → `TryEnter`; `Advance(1s)` → `TryEnter` 2 lần | 29s: false. 30s: lần 1 true, `State = HalfOpen`, log M4; lần 2 false |
| T04 | AC-04, AC-05, R5, R7 | Unit | Breaker HalfOpen (như T03) | (a) `OnSuccess`; (b) cách khác: `OnFailure`, `Advance(29s)` → `TryEnter`, `Advance(1s)` → `TryEnter` | (a) `State = Closed`, log M6. (b) `State = Open`, log M4 rồi M3; 29s false; 30s true |
| T05 | AC-07, R6 | Unit | Breaker HalfOpen | `OnAbandoned`, rồi `TryEnter` ngay (không tua giờ) | `TryEnter` true, `State = HalfOpen`, log không có M3 mới |
| T06 | R3 (US mục 9) | Unit | Breaker Open | `OnSuccess` (lệnh cũ về muộn), rồi `TryEnter` | `State = Open`, `TryEnter` false |
| T07 | AC-10, R4, R10 | Unit | Breaker Open, ghi nhận số dòng log = n | `TryEnter` 100 lần | Cả 100 lần false, số dòng log vẫn = n (không M3, M4, M6 mới) |
| T08 | AC-06, R5 | Unit | Breaker Open, tua giờ đủ 30s | 20 luồng gọi `TryEnter` cùng lúc (`Barrier` + `Task.Run`) | Đúng 1 lần true, 19 lần false, log có đúng 1 dòng M4 |
| T09 | R2 | Unit | `RedisGuard` (threshold 5) | (a) action ném `RedisConnectionException` 5 lần; (b) guard mới, action ném `JsonException` 5 lần | (a) Mỗi lần ném `RedisUnavailableException`, sau lần 5 `State = Open`. (b) Ném lại `JsonException`, `State = Closed` |
| T10 | R2 | Unit | `RedisGuard` với `OperationTimeoutMs = 100`, `TimeProvider.System` | action = `Task.Delay(Infinite, t)` | Ném `RedisUnavailableException` trong < 1 giây, tính 1 lỗi |
| T11 | AC-07, R6 | Unit | `RedisGuard` đang HalfOpen (`ManualTimeProvider`) | action = `Task.Delay(Infinite, t)`, người gọi hủy `ct`; rồi gọi lại với action thành công | Lần 1 ném `OperationCanceledException`, không có M3. Lần 2 action được chạy, `State = Closed`, log M6 |
| T12 | AC-11, R11 | Unit | `RedisGuard` với `FailureThreshold = 3` | action ném `RedisConnectionException` 3 lần | Sau lần 3: `State = Open`, log M3. Sau lần 2: vẫn Closed |
| T13 | R1, R4 | Unit | `RedisCacheService` với `IDistributedCache` giả luôn ném `RedisConnectionException` (đếm số lần gọi), `RedisGuard` threshold 5 | `GetAsync` 3 lần, `SetAsync` 2 lần, `RemoveAsync` 2 lần | `GetAsync` trả `null`; Set, Remove không ném. Cache giả bị gọi đúng 5 lần (2 lần cuối bị bộ ngắt chặn) |
| T14 | AC-02, R1, R2 | Unit | `PermissionService` + `RedisCacheService` (cache giả như T13) + `IPermissionRepository` giả trả `["system_config.manage"]` | `GetPermissionsAsync` 4 lần (4 request) | Cả 4 lần trả đúng quyền. Số lần gọi cache giả sau mỗi request: 2, 4, 5, 5 (request 3 làm Open, request 4 không chạm Redis) |
| T15 | AC-08, R8 | Unit | `InfrastructureRegistrationTests`: cấu hình `ConnectionStrings:Redis = "localhost:1"`, không có Redis | Build provider, resolve `ICacheService` và `RedisGuard` | Resolve thành công, không ném, không chờ kết nối |
| T16 | AC-11, R11, M7 | Unit | Cấu hình `Redis:FailureThreshold = 0` (và ca khác `Redis:BreakSeconds = 601`) | Resolve `IOptions<RedisOptions>.Value` | Ném `OptionsValidationException`. Không có mục `Redis` thì nhận mặc định 5/30/1000/2000 |
| T17 | R1 (hồi quy) | Integration | `RedisFixture` đổi sang `services.AddLogging(); services.AddRedis(container.GetConnectionString())` | Chạy các test có sẵn trong `RedisCacheServiceTests` | Tất cả xanh, key vẫn có tiền tố `rallyhub:` |
| T18 | AC-02, R2, R3, R4 | Integration | `RedisOutageTests`: container Redis riêng, `BreakSeconds = 2`, đã `SetAsync("k", "v")` | `PauseAsync` container; `GetAsync("k")` 6 lần, đo thời gian từng lần | Lần 1–5 trả `null`, mỗi lần ≤ 1,5 giây. Lần 6 < 50 ms. `RedisGuard.State = Open` |
| T19 | AC-04, R5, R7, R10 | Integration | Tiếp T18 (đang Open, container pause) | `UnpauseAsync`, chờ 2,5 giây, `SetAsync("k2","v2")`, `GetAsync("k2")` | Đọc được `"v2"`. `State = Closed`. Log có M4 rồi M6 |
| T20 | AC-01, R2, R10 (D10) | Integration | `RedisOutageTests` ca khác: container riêng đang chạy, đã gọi 1 lệnh thành công | `StopAsync` container; `GetAsync("k")` | Trả `null` trong < 500 ms (không xếp hàng chờ 1 giây). Log có M2 (Warning) |
| T21 | AC-01, AC-09, R1, R9 | Integration | Factory kế thừa `AuthApiFactory`; admin đã đăng nhập; `Redis.StopAsync()` | `GET /api/v1/platform-configs`; `GET /health/ready` | Configs: 200, `totalCount = 6`, ≤ 2,5 giây. Ready: 200, body `Degraded` |
| T22 | AC-02, R2, R3, R4 | Integration | Factory riêng, `Redis:BreakSeconds = 30`; admin đã đăng nhập; `Redis.PauseAsync()` | `GET /api/v1/platform-configs` 4 lần liên tiếp, đo thời gian | Cả 4 lần 200 và cùng dữ liệu. Lần 1, 2 ≤ 2,5 giây; lần 3 ≤ 1,5 giây; lần 4 ≤ 0,5 giây. Sau lần 3 `RedisGuard.State = Open` (lấy từ `factory.Services`) |
| T23 | AC-08, R8 | Integration | Factory riêng với `ConnectionStrings:Redis = "127.0.0.1:1"` (không có Redis) | Khởi động app, đăng nhập admin, `GET /api/v1/platform-configs` | App khởi động, đăng nhập thành công, configs trả 200 trong ≤ 2,5 giây |
| T24 | AC-09, R9 | Integration | Factory riêng; `Postgres.StopAsync()` | `GET /health/ready` | 503, body `Unhealthy` |
| T26 | R1 (biên: không có quyền) | Integration | Factory như T21, Redis đã dừng; người dùng thường (tạo bằng `AddUserAsync`, không có `system_config.manage`) đã đăng nhập | `GET /api/v1/platform-configs` | 403, `code = Auth.Forbidden`: đọc thẳng DB không cấp nhầm quyền |
| T25 | AC-04, R7, R10 | Thủ công | `docker compose up -d`, API chạy, admin đăng nhập | `docker compose stop redis`, gọi configs 3 lần; `docker compose start redis`, chờ 30 giây, gọi configs | Log có M2, M3; sau khi bật có M5, rồi M4, M6. `redis-cli KEYS 'rallyhub:*'` thấy key quyền |

Phủ quy tắc:
- R1: T13, T14, T21, T26. R2: T09, T10, T14, T18, T20. R3: T01, T02, T06.
- R4: T03, T07, T13, T18. R5: T03, T04, T08, T19. R6: T05, T11.
- R7: T04, T19, T25. R8: T15, T23. R9: T21, T24. R10: T07, T19, T20, T25. R11: T12, T16.

Test hiện có cần sửa kỳ vọng: không có. `ApiFoundationTests.Health_endpoints_are_healthy` vẫn mong `Healthy` khi Redis sống.

## 11. External API

Không áp dụng: không gọi dịch vụ bên ngoài mới. Redis là hạ tầng có sẵn, cấu hình ở mục 2.3.

## 12. Rủi ro & câu hỏi

| # | Nội dung | Trạng thái |
| --- | --- | --- |
| 1 | Chưa kiểm `RedisCache` 8.0.11 có dùng `ConnectionMultiplexerFactory` khi không đặt `Configuration` hay không. Nếu không, đặt `options.ConfigurationOptions = config` và bỏ multiplexer dùng chung cho cache; health check vẫn dùng multiplexer riêng | Kiểm lúc code (bước 3) |
| 2 | Chưa kiểm `BacklogPolicy.FailFast` có trong StackExchange.Redis 2.7.27 hay không. Build sẽ báo; T20 kiểm hành vi | Kiểm lúc code |
| 3 | Chưa kiểm Testcontainers 4.8.1 có `PauseAsync` và `UnpauseAsync` hay không. Không có thì T18, T19, T22 dùng cách khác (ví dụ `docker pause` qua `ExecAsync` của Docker client) và báo leader | Kiểm lúc code |
| 4 | Test đo thời gian (T10, T18, T20–T23) có thể chập chờn trên CI chậm. Ngưỡng đã chừa khoảng 0,5 giây | Chấp nhận |
| 5 | `ConnectionMultiplexer.Connect` trong factory là gọi đồng bộ. Lần đầu khi Redis chết thì giữ 1 thread tối đa `ConnectTimeoutMs` (2 giây) | Chấp nhận (US R8) |
| 6 | Không `StopAsync` rồi `StartAsync` container trong test hồi phục, vì Testcontainers cấp cổng mới. Hồi phục khi tắt hẳn (M5) kiểm bằng tay ở T25 | Chấp nhận |
| 7 | Khi Redis chết, mỗi request có kiểm quyền đọc DB, nên tải DB tăng. Lượng request hiện thấp | Chấp nhận |

Không có câu hỏi mở.

## 13. References

- US: `docs/stories/US-PLATFORM-001-chay-tiep-khi-bo-nho-dem-loi.md`
- Plan: `store/plan-coding/redis-circuit-breaker.md` (không commit, đã duyệt 2026-12-16)
- ADR: ADR-001 (bốn project: bộ ngắt nằm ở infrastructure), ADR-005 (thời gian qua `TimeProvider`)
- Database: `docs/database/overview.md` (không đụng)
- Code mẫu:
  - `infrastructure/DependencyInjection.cs` (`AddValidatedOptions`);
  - `infrastructure/services/JwtTokenService.cs` (options nằm cùng file service);
  - `tests.unit/behaviors/TestSupport.cs`;
  - `tests.integration/infrastructure/RedisCacheServiceTests.cs`;
  - `tests.integration/api/AuthApiFactory.cs`, `PlatformConfigApiTests.cs`.

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-16 | kelangthang | Tạo mới từ US-PLATFORM-001 (approved) và plan đã duyệt |
