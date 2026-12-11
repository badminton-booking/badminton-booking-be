# Hướng dẫn đóng góp

Bạn chỉ cần viết **nghiệp vụ**: lỗi, response, transaction, log, đăng nhập, phân quyền, song ngữ, đăng ký DI đã có sẵn.

## 1. Cấu trúc project

| Project | Chứa gì | Được tham chiếu |
|---|---|---|
| `domain` | Entity, enum, exception, interface repository, luật nghiệp vụ thuần | Không ai |
| `application` | `common/`: `Result`, `Messages` (`ICommand`, `IQuery`...), pipeline, `Ports` (interface dịch vụ ngoài), `.resx`. `features/<cụm>/`: command/query + validator + handler, DTO, mã lỗi | `domain` |
| `infrastructure` | `persistence/`: EF Core, repository, migration, seeder. `services/`: JWT, mật khẩu, email, ảnh, Redis, Google | `application` |
| `api` | `Program.cs`, `endpoints/` (Carter), `setup/` (middleware, auth, Swagger, ghép các tầng) | `application`, `infrastructure` |

- Namespace viết thường, đúng theo thư mục. Riêng `api` có `RootNamespace` = `be_rallyhubv2`, nên `api/endpoints/` là `be_rallyhubv2.endpoints`, `api/setup/` là `be_rallyhubv2.setup`.
- Interface **database** đặt ở `domain/repositories`. Interface **dịch vụ ngoài** đặt ở `application/common/Ports.cs`.
- Các luật tầng được kiểm tự động (`tests.unit/architecture`), vì gộp còn 4 project nên compiler không tự chặn nữa. Test đỏ thì sửa code, đừng nới luật.

Một request đi qua:

```
Endpoint → log → validate → cache (query có ICacheable) → dịch lỗi constraint → transaction (command) → Handler → Repository
```

## 2. Thêm một tính năng

Mẫu để đọc và copy: **PlatformConfigs** (`GET` cho luồng đọc, `PUT` cho luồng ghi).

Mọi file của một tính năng nằm trong `application/features/<cụm>/` (mẫu đầy đủ nhất: `features/identity/Login.cs`).

| Bước | Tạo gì | File mẫu |
|---|---|---|
| 1. DTO và mã lỗi | `<Cụm>Dtos.cs`: `XRequest`, `XResponse`; `<Cụm>Errors.cs` | `features/platform/PlatformDtos.cs`, `features/identity/IdentityErrors.cs` |
| 2. Use case | 1 use case = 1 file `<UseCase>.cs`: record `XCommand` / `XQuery` + `XValidator` (kiểm hình dạng dữ liệu) + `XHandler` (nghiệp vụ, trả `Result`) | `features/platform/UpdatePlatformConfig.cs`, `features/platform/ListPlatformConfigs.cs` |
| 3. Repository | `IXxxRepository` (`domain/repositories/`) + `XxxRepository` (`infrastructure/persistence/repositories/`) | `ConfigRepository` |
| 4. Endpoint và test | `api/endpoints/<Cụm>Endpoints.cs`: `<Cụm>Endpoints : ApiEndpoint, ICarterModule`; unit cho handler, integration cho endpoint | `PlatformEndpoints`, `PlatformConfigApiTests` |

Tên type phẳng: **`XCommand`, `XQuery`, `XRequest`, `XResponse`** (vd `UpdatePlatformConfigCommand`, `PlatformConfigResponse`), không lồng trong `static class Command`/`Response`.

Không phải sửa `Program.cs` hay đăng ký DI: handler, validator, repository, endpoint được quét tự động.

### Quy tắc bắt buộc

- Handler **không** gọi `SaveChanges`. Behavior tự lưu khi `Result` thành công, rollback khi thất bại.
- Lỗi nghiệp vụ trả bằng `Result.Failure(...)`, không ném exception.
- Endpoint chỉ gửi `XCommand` / `XQuery` qua `ISender`, không dùng repository hay `AppDbContext` (luật kiến trúc sẽ đỏ).
- Endpoint cần bảo vệ phải có `.RequirePermission(...)` hoặc `.RequireAuthorization()`.
- Đọc thì dùng `AsNoTracking()`; sắp sửa thì không.
- Phân trang phải có `OrderBy`.

### Mã lỗi và song ngữ

1. Khai báo trong `features/<cụm>/<Cụm>Errors.cs`, tên `<Cụm>.<ĐiềuGì>` (vd `Booking.SlotTaken` trong `features/booking/BookingErrors.cs`).
2. Thêm câu vào **cả hai** file `application/common/ErrorMessages.resx` và `ErrorMessages.vi.resx`.
3. Thêm class lỗi mới vào `AllCodes()` trong `ErrorMessagesTests`.
4. Lỗi sinh từ constraint của database: thêm vào `ConstraintErrorMap` (`application/common/ConstraintViolationBehavior.cs`).
5. Chỉ lỗi trả từ handler mới dùng `{0}`; thông báo của validator thì không.

| Loại lỗi | HTTP |
|---|---|
| Dữ liệu sai kiểu, JSON hỏng | 400 |
| Chưa đăng nhập | 401 |
| Thiếu quyền | 403 |
| Không tìm thấy | 404 |
| Xung đột | 409 |
| Vi phạm luật kiểm tra | 422 |

Mọi lỗi trả về dạng `ProblemDetails` kèm trường `code`. Ngôn ngữ theo header `Accept-Language` (mặc định `vi`).

### Tham số

| Loại | Quy ước |
|---|---|
| Phân trang | `[AsParameters] PageQuery`; mặc định 10, tối đa 100; trả `PagedResult<T>` |
| Ngày, giờ trong ngày | `DateOnly` (`yyyy-MM-dd`), `TimeOnly` (`HH:mm`), hiểu theo giờ Việt Nam |
| Thời điểm | `DateTimeOffset`, lưu UTC; dùng `VietnamTime` để đổi |
| Giờ hiện tại | Nhận `TimeProvider`, không gọi `DateTime.Now` |
| Tiền | `long`, đơn vị đồng; validator dùng `.VndAmount()` |

### Quyền

Thêm quyền mới: khai báo ở `domain/PermissionCodes.cs`, rồi thêm vào `ReferenceData.Permissions` và `ReferenceData.RolePermissions` trong `infrastructure/persistence/seeding/ReferenceDataSeeder.cs`. Seeder tự nạp khi khởi động. Quyền được cache 1 phút.

## 3. Đăng nhập (dành cho người làm FE và BE)

Access token và refresh token nằm trong **cookie HttpOnly**. FE không đọc, không lưu, không gắn token.

| Endpoint | Việc |
|---|---|
| `GET /api/v1/auth/me` | Kiểm tra đã đăng nhập chưa; trả thông tin user và quyền |
| `POST /api/v1/auth/login` | Đăng nhập bằng email, mật khẩu |
| `POST /api/v1/auth/google` | Đăng nhập hoặc đăng ký bằng Google |
| `POST /api/v1/auth/refresh` | Đổi cookie mới khi access token hết hạn |
| `POST /api/v1/auth/logout` | Thu hồi refresh token, xóa cookie |

- FE phải gửi `credentials: "include"` và origin của FE phải nằm trong `Cors:AllowedOrigins`.
- Request ghi (`POST`, `PUT`, `PATCH`, `DELETE`) từ origin lạ bị chặn (chống CSRF).
- Trong handler, lấy người đang đăng nhập qua `ICurrentUser`.

## 4. Quy tắc cho các tính năng có tiền và đặt sân

- **Đặt sân:** trong transaction, khóa dòng sân trước khi ghi (`SELECT 1 FROM courts WHERE id = ... FOR NO KEY UPDATE`). Nhiều sân thì khóa theo thứ tự `Id`.
- **Webhook thanh toán:** có thể gửi lặp. Giao dịch đã ghi rồi thì trả thành công và bỏ qua.
- **Không** nới hay xóa constraint database để "cho chạy được".

## 5. Database

- Sửa entity hoặc configuration thì tạo migration trong cùng PR (lệnh ở [README](README.md)). CI sẽ đỏ nếu quên.
- Không sửa migration đã merge; tạo migration mới.
- Thêm cấu hình nền tảng mới: thêm vào `ReferenceData.PlatformConfigs` (`infrastructure/persistence/seeding/ReferenceDataSeeder.cs`) **và** `PlatformConfigRules` (`domain/PlatformConfigRules.cs`).

## 6. Nhánh, commit, PR

- Nhánh từ `develop`: `feature/...`, `bugfix/...`, `hotfix/...`, `release/...`.
- Commit theo Conventional Commits: `type(scope): mô tả`, với type là `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `chore`, `build`, `ci`.
  Ví dụ: `feat(booking): add create booking`.
- Hook tự format khi commit, kiểm tên nhánh, build và chạy test đơn vị trước khi push.
- Merge vào `develop` và `main` chỉ qua PR, hai job CI (`Build & Test`, `Migrations on PostgreSQL`) phải xanh.
- Một PR làm một việc. PR nhỏ dễ review hơn.