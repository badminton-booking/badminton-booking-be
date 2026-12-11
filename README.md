# RallyHub — Backend

API đặt sân cầu lông. ASP.NET Core 8, PostgreSQL, Redis, Clean Architecture + CQRS (MediatR).

## Cần cài

| Công cụ | Ghi chú |
|---|---|
| [.NET SDK 8](https://dotnet.microsoft.com/download/dotnet/8.0) | `dotnet --version` phải ra `8.x` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Chạy PostgreSQL, Redis, Mailpit và test tích hợp |
| Git | Trên Windows cài Git for Windows (hook cần Git Bash) |

## Chạy lần đầu

**1. Lấy code, cài công cụ và git hook** (tại thư mục gốc của repo):

```powershell
git clone https://github.com/badminton-booking/badminton-booking-be.git
cd badminton-booking-be
dotnet tool restore
dotnet husky install
```

**2. Tạo file cấu hình:**

```powershell
cd be_rallyhubv2
Copy-Item be_rallyhubv2.api/appsettings.Example.json be_rallyhubv2.api/appsettings.json
```

Mở `be_rallyhubv2.api/appsettings.json` và điền:

| Mục | Điền gì |
|---|---|
| `Jwt:SigningKey` | Chuỗi ngẫu nhiên, ít nhất 32 ký tự |
| `PasswordHashing:Pepper` | Chuỗi ngẫu nhiên khác, ít nhất 16 ký tự |
| `BootstrapAdmin` | Email và mật khẩu của tài khoản admin đầu tiên |
| `Google:ClientId` | Chỉ cần khi thử đăng nhập Google |
| `Cloudinary` | Chỉ cần khi thử tải ảnh |

Sinh chuỗi ngẫu nhiên (PowerShell 7):

```powershell
[Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(48))
```

`appsettings.json` đã nằm trong `.gitignore`. **Không bao giờ commit mật khẩu hay khóa.**

**3. Bật dịch vụ và chạy API:**

```powershell
docker compose up -d --wait
dotnet run --project be_rallyhubv2.api
```

Ở môi trường Development, API tự tạo bảng (migrate) và nạp dữ liệu gốc (seed) khi khởi động.

| Địa chỉ | Dùng để |
|---|---|
| http://localhost:5029/swagger | Thử API |
| http://localhost:5029/health/ready | Kiểm tra database và Redis |
| http://localhost:8025 | Xem email gửi thử (Mailpit) |
| http://localhost:5029/google-test.html | Thử đăng nhập Google |

Trong Swagger, gọi `POST /api/v1/auth/login` là xong: trình duyệt tự giữ cookie, không cần dán token.

## Trùng cổng

Nếu máy đã có PostgreSQL hoặc Redis chiếm cổng: copy `.env.sample` thành `.env`, đổi cổng (vd `POSTGRES_PORT=5433`), rồi sửa cổng tương ứng trong `appsettings.json`.

## Test

```powershell
dotnet test be_rallyhubv2.tests.unit          # nhanh, không cần Docker
dotnet test be_rallyhubv2.sln                 # tất cả, cần Docker Desktop đang chạy
```

Test tích hợp tự tạo container riêng, không đụng dữ liệu trong `docker compose`.

## Lệnh hay dùng

Chạy trong thư mục `be_rallyhubv2/`:

```powershell
# Tạo migration sau khi sửa entity
dotnet ef migrations add TenThayDoi --project be_rallyhubv2.infrastructure --startup-project be_rallyhubv2.api

# Sửa lỗi định dạng (CI sẽ chặn nếu sai)
dotnet format whitespace be_rallyhubv2.sln

# Tắt dịch vụ (giữ dữ liệu) / tắt và xóa sạch dữ liệu
docker compose down
docker compose down -v
```

## Lỗi hay gặp

| Hiện tượng | Nguyên nhân |
|---|---|
| `Thiếu cấu hình ConnectionStrings:...` | Chưa tạo `appsettings.json` |
| App không khởi động, báo lỗi options | Thiếu hoặc quá ngắn: `Jwt:SigningKey`, `PasswordHashing:Pepper` |
| Cấu hình sửa mà không có tác dụng | Có `appsettings.Development.json` đang ghi đè |
| Đăng nhập admin trả 401 | `BootstrapAdmin` để trống ở lần chạy đầu, hoặc tài khoản đã tồn tại với mật khẩu khác |
| Đăng nhập trả 429 | Giới hạn 5 lần mỗi phút |
| `POST`/`PUT` từ Postman trả 403 `Common.OriginNotAllowed` | Thêm header `Origin: http://localhost:3000` |
| `Run "dotnet tool restore"` | Chưa chạy bước 1 |

## Đóng góp

Đọc [CONTRIBUTING.md](CONTRIBUTING.md) trước khi viết tính năng.