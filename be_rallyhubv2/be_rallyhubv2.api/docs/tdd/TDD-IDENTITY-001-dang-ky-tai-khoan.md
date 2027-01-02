---
id: TDD-IDENTITY-001
story: US-IDENTITY-001
status: approved
author: kelangthang
reviewer: kelangthang
version: 2
updated: 2027-01-02
---

# TDD-IDENTITY-001: Đăng ký tài khoản bằng email và mật khẩu

## 1. Context & Goals

### 1.1 Problem

Hiện trạng code (nhánh `develop`):

- Đã có: đăng nhập mật khẩu (`Login.cs`), đăng nhập Google (`GoogleLogin.cs`), `refresh`, `logout`, `me`. Chưa có đăng ký.
- `LoginHandler` đã báo `Identity.EmailNotVerified` (M12) khi đúng mật khẩu mà tài khoản chưa xác thực, và không gửi mã (R18 giữ nguyên).
- `GoogleLoginHandler.LinkOrRegisterAsync` đã chuyển tài khoản chưa xác thực thành đã xác thực và xóa mật khẩu khi đăng nhập Google cùng email (R19 giữ nguyên).
- Bảng `users` có `ux_users_email` (unique, tính cả dòng đã xóa mềm) và `ck_users_email_normalized`. `ConstraintErrorMap` đã ánh xạ `ux_users_email` sang `Identity.EmailTaken` (M6).
- `UserStatus` đã có `NotVerified`, `Verified`, `Banned`. `User.EmailVerifiedAt` đã có.
- `IEmailSender` (`SmtpEmailSender`) đã có, nhưng không gọi `AuthenticateAsync` dù `MailOptions` có `UserName`, `Password`. Mailpit trên máy nhận được, máy chủ cần đăng nhập (như `smtp.gmail.com` trong `appsettings.json`) thì từ chối. Chưa có mẫu email.
- `ICacheService` (Get/Set/Remove) nuốt lỗi Redis (TDD-PLATFORM-001) và không có thao tác nguyên tử, nên không dùng được cho mã xác thực.
- Bộ ngắt Redis (`RedisGuard`) và `IConnectionMultiplexer` dùng chung đã merge (TDD-PLATFORM-001).

US-IDENTITY-001 yêu cầu: đăng ký (R1–R6), gửi mã (R7–R12), xác thực (R13–R16), gửi lại (R17), giữ nguyên đăng nhập và Google (R18, R19), nơi lưu mã lỗi thì báo M15 (R20).

### 1.2 Goals

- 3 API công khai: đăng ký, xác thực, gửi lại mã.
- Mã xác thực lưu trong Redis (US D20), thao tác nguyên tử bằng script Lua qua `RedisGuard`, không thêm bảng, không migration.
- Tài khoản mới: chưa xác thực, chỉ có vai trò khách hàng (R5). Xác thực đúng thì đăng nhập ngay bằng cookie, giống `Login`.
- Mọi email đã có tài khoản báo M6, tài khoản bị khóa báo M14, không đổi gì, không gửi email (R6).
- Redis không dùng được: cả 3 API báo M15 trước mọi kiểm tra tài khoản và không đổi gì (R20).

### 1.3 Non-goals

- Đăng nhập Google, đăng nhập mật khẩu (đã có, không sửa). Quên mật khẩu, đổi mật khẩu, sửa hồ sơ.
- Thêm mật khẩu cho tài khoản Google. Đăng ký chủ sân. Khóa, xóa, dọn tài khoản chưa xác thực.
- Email tiếng Anh. Mẫu email chỉnh sửa được qua cấu hình.
- Cách dự phòng khi Redis lỗi (lưu mã nơi khác): US D25 đã để ADR và task kỹ thuật riêng.
- Đổi giới hạn request theo IP của nhóm auth (xem 2.3).

## 2. Architecture

### 2.1 File tạo mới / sửa

| Project | File | Tạo / Sửa | Nội dung |
| --- | --- | --- | --- |
| application | `common/Ports.cs` | Sửa | Thêm `IVerificationCodeStore`, `CodeAttemptOutcome` (enum), `IssueOutcome` (enum `Issued`, `Denied`), `VerificationStoreUnavailableException` |
| application | `features/identity/IdentityDtos.cs` | Sửa | `RegisterRequest(Email, Password, FullName)`, `VerifyEmailRequest(Email, Password, Code)`, `ResendVerificationRequest(Email)` |
| application | `features/identity/IdentityErrors.cs` | Sửa | 9 mã lỗi mới (mục 8) |
| application | `features/identity/Register.cs` | Tạo | `RegisterCommand` + `RegisterValidator` + `RegisterHandler` |
| application | `features/identity/VerifyEmail.cs` | Tạo | `VerifyEmailCommand` + `VerifyEmailValidator` + `VerifyEmailHandler` |
| application | `features/identity/ResendVerification.cs` | Tạo | `ResendVerificationCommand` + `ResendVerificationValidator` + `ResendVerificationHandler` |
| application | `features/identity/VerificationCodeSender.cs` | Tạo | Sinh mã 6 chữ số, băm, gọi kho mã, xếp việc gửi email vào `IPostCommitActionQueue`. Chứa hằng số 15 phút, 60 giây, 10 lần, 24 giờ, 5 lần sai. Gồm cả mẫu email tiếng Việt (R11) |
| application | `DependencyInjection.cs` | Sửa | `service.AddScoped<VerificationCodeSender>()` (cạnh `SessionIssuer`) |
| application | `common/ErrorMessages.resx`, `ErrorMessages.vi.resx` | Sửa | Câu cho 9 mã lỗi mới |
| infrastructure | `services/RedisVerificationCodeStore.cs` | Tạo | Cài `IVerificationCodeStore` bằng `IConnectionMultiplexer` + `RedisGuard` + 2 script Lua |
| infrastructure | `DependencyInjection.cs` | Sửa | Trong `AddRedis`: `services.AddSingleton<IVerificationCodeStore, RedisVerificationCodeStore>()` |
| infrastructure | `services/SmtpEmailSender.cs` | Sửa | Đăng nhập SMTP khi `Mail:UserName` có giá trị; `client.Timeout = 10_000` ms (mục 2.3, ghi chú 15) |
| api | `endpoints/AuthEndpoints.cs` | Sửa | 3 route mới trong group `auth`; dùng lại `SignIn` có sẵn |
| tests.unit | `features/identity/RegisterTests.cs` | Tạo | T01–T06 |
| tests.unit | `features/identity/VerifyEmailTests.cs` | Tạo | T07–T10, T12 |
| tests.unit | `features/identity/ResendVerificationTests.cs` | Tạo | T11, T12 |
| tests.unit | `features/identity/IdentityFakes.cs` | Tạo | `FakeUserRepository`, `FakeRoleRepository`, `FakeVerificationCodeStore`, `CapturingEmailSender` |
| tests.unit | `behaviors/TestSupport.cs` | Sửa | Thêm `AdvanceableTimeProvider` (có `GetUtcNow`, `Advance`), vì `ManualTimeProvider` chỉ đổi `GetTimestamp` |
| tests.integration | `infrastructure/RedisVerificationCodeStoreTests.cs` | Tạo | T13–T20, container Redis riêng |
| tests.integration | `api/RegisterApiTests.cs` | Tạo | T21–T34 |
| tests.integration | `infrastructure/SmtpEmailSenderMailpitTests.cs` | Sửa | T35 |
| tests.integration | `api/IdentityTestDoubles.cs` | Tạo | `CapturingEmailSender` (đọc mã từ email), `AdvanceableTimeProvider`, `RegisterApiFactory` (kế thừa `AuthApiFactory`; thay `IEmailSender`, `TimeProvider`; đặt `Redis:BreakSeconds=2`; có `PauseRedisAsync`, `UnpauseRedisAsync`) |

Không sửa `Program.cs`, `Login.cs`, `GoogleLogin.cs`, `ICacheService`, `PermissionService`. Không thêm package. Không có migration. Mã lỗi M15 dùng lại `Common.Unexpected` có sẵn nên không thêm mã.

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE[Frontend] -->|HTTP + Origin| EP[AuthEndpoints]
    EP -->|ISender| PL[Pipeline: Log → Validate → Constraint → Transaction]
    PL --> H[Register / VerifyEmail / ResendVerification Handler]
    H --> UR[IUserRepository]
    UR --> DB[(PostgreSQL)]
    H --> VS[IVerificationCodeStore]
    VS --> G[RedisGuard + bộ ngắt]
    G --> RD[(Redis)]
    H -->|xếp hàng sau commit| Q[IPostCommitActionQueue]
    Q --> ES[IEmailSender]
```

### 2.3 Ghi chú thiết kế

1. **Kho mã là cổng riêng, không dùng `ICacheService`.** `ICacheService` nuốt lỗi Redis nên không báo được R20, và không có thao tác nguyên tử. `IVerificationCodeStore` ném `VerificationStoreUnavailableException` khi Redis lỗi hoặc bộ ngắt Open. Lớp cài đặt đổi `RedisUnavailableException` (của TDD-PLATFORM-001) thành ngoại lệ này, vì tầng application không biết Redis.
2. **M15 là ngoại lệ, không phải `Result`.** Nó rơi xuống `GlobalExceptionHandler`: HTTP 500, `code` `Common.Unexpected`, câu "Đã có lỗi xảy ra. Vui lòng thử lại sau." Đúng M15 của US, không cần thêm mã lỗi. `TransactionBehavior` rollback nên "không đổi gì". Đổi lại, mỗi request lỗi ghi một log lỗi (rủi ro 6).
3. **R20 "trước mọi kiểm tra tài khoản":** bước đầu của cả 3 handler là `store.EnsureAvailableAsync` (lệnh `PING` qua `RedisGuard`).
4. **Chỉ lưu băm, không lưu mật khẩu.** R13 so mật khẩu với `users.password_hash` bằng `IPasswordHasher.Verify`. Kho mã lưu băm của mã: `ITokenService.HashToken("{email}:{mã}")` (dùng lại hàm có sẵn).
5. **Một hash Redis cho mỗi email** (mục 3.4). Mọi quyết định (khoảng cách 60 giây, tối đa 10 lần, đếm sai, hết hạn, đã dùng) chạy trong một script Lua nên nguyên tử: 2 request cùng lúc không thể cùng qua. Script nhận `now` (mili giây) từ `TimeProvider` của app, nên test tua giờ được.
6. **Hạn mã tính bằng `now - sentAt`, không bằng TTL Redis.** Cần giữ bản ghi sau 15 phút để R15 phân biệt "sai mã" (M8) với "đúng mã nhưng hết hạn" (M9). Hash sống 24 giờ kể từ lần gửi đầu tiên (cũng là cửa sổ đếm R10), thêm tối đa 15 phút nếu có mã gửi sát cuối cửa sổ (mục 3.4).
7. **Đăng ký: kiểm tra Redis trước, ghi mã sau commit.** Nếu ghi mã trước commit, 2 request đăng ký cùng email cùng lúc làm request thua (bị `ux_users_email` chặn, M6) vẫn ghi đè mã của request thắng. Vì vậy `RegisterHandler` chỉ xếp việc "ghi mã và gửi email" vào `IPostCommitActionQueue`; hàng đợi chỉ chạy khi commit thành công và nuốt lỗi (R12). Hệ quả: Redis chết đúng giữa `PING` và commit thì tài khoản có nhưng chưa có mã, người dùng bấm Gửi lại (rủi ro 4).
8. **Xác thực: đánh dấu "đã dùng" trước commit.** Script đặt `state=used` rồi handler mới đổi trạng thái tài khoản. Lần xác thực thứ 2 cùng lúc nhận `AlreadyUsed` và báo M10 (mục 9). Nếu commit thất bại thì mã đã dùng, người dùng gửi lại (rủi ro 3).
9. **Email người dùng đã chuẩn hóa (R2) ở handler** (`Trim().ToLowerInvariant()`), giống `LoginHandler`. Validator đo độ dài trên chuỗi đã cắt bằng `Must(x => x.Trim().Length <= ...)`, vì FluentValidation 12 đã bỏ `Transform`. `EmailAddress()` chỉ kiểm có một dấu @ ở giữa nên " An@Gmail.com " vẫn qua. Mỗi trường dùng `Cascade(CascadeMode.Stop)` để chỉ báo 1 lỗi.
10. **Chống dò thời gian:** email không có tài khoản thì `VerifyEmailHandler` vẫn gọi `passwordHasher.Hash` rồi báo M8, giống `LoginHandler`.
11. **Giới hạn IP:** 3 route dùng `RequireRateLimiting(RateLimitPolicies.Auth)` như `login`, `google` (mặc định 5 request mỗi phút mỗi IP). Đây là lớp bảo vệ kỹ thuật cạnh R14, R9, R10. Quá giới hạn trả 429 `Common.RateLimited` (có sẵn).
12. **Mã lỗi theo HTTP** (`ApiProblem.StatusOf`): M7 và M9 dùng `Error.Failure` nên ra 400, vì `ErrorType` chưa có "quá nhiều lần" hay 503.
13. **Thành công trả:** đăng ký 204 và gửi lại 204 (không có dữ liệu). Xác thực 200 trả `UserInfoResponse` và đặt cookie như `login`.
14. **Handler không gọi `SaveChanges`** (luật AGENTS.md). `TimeProvider` cho mọi mốc thời gian. Đăng ký, xác thực, gửi lại đều là `ICommand`. `RegisterCommand` và `VerifyEmailCommand` đánh dấu `ISensitiveRequest` (không ghi mật khẩu, mã vào log).
15. **Sửa `SmtpEmailSender` trong TDD này.** Lỗi gửi email bị nuốt (R12), nên nếu không đăng nhập SMTP thì trên môi trường thật mọi đăng ký đều "thành công" mà không ai nhận được mã. `UserName` trống thì không đăng nhập, giữ nguyên hành vi với Mailpit. Thời gian chờ 10 giây (mặc định MailKit là 2 phút) vì email gửi ngay trong request.

## 3. Data Model

Không áp dụng: dùng bảng có sẵn `users`, `user_profiles`, `user_roles`, `roles`; không sửa entity hay configuration (`touches_db: false`).

### 3.1 Entity / bảng

| Entity (bảng) | Thay đổi | Chi tiết |
| --- | --- | --- |
| `users` | Không đổi | Ghi `email` (đã chuẩn hóa), `password_hash`, `status = NotVerified`. Xác thực: `status = Verified`, `email_verified_at = now` |
| `user_profiles` | Không đổi | Ghi `full_name` (đã cắt khoảng trắng, 1 đến 150 ký tự) |
| `user_roles` | Không đổi | 1 dòng vai trò `Customer` (R5) |

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc | Database (tên constraint/index) | Hay handler kiểm |
| --- | --- | --- |
| Email duy nhất trên toàn hệ thống, kể cả tài khoản đã xóa mềm (R6, mục 9 của US) | `ux_users_email` (unique, `UserConfiguration`) | Cả hai: handler tra `GetByEmailAsync` trước (M6, M14). Hai request cùng lúc thì `ux_users_email` chặn, `ConstraintErrorMap` ánh xạ sang `Identity.EmailTaken`. Tài khoản đã xóa mềm không thấy qua `GetByEmailAsync` nên chỉ `ux_users_email` chặn (M6) |
| Email là chữ thường, đã bỏ khoảng trắng (R2) | `ck_users_email_normalized` (`email = lower(btrim(email))`) | Handler chuẩn hóa trước khi ghi; check chỉ là lưới an toàn |
| Độ dài email 320, họ tên 150 (R2, R4) | `HasMaxLength(320)`, `HasMaxLength(150)` | Validator (M2, M5) kiểm trước |
| 1 hồ sơ cho 1 user | `ux_user_profiles_user_id` | Handler tạo 1 hồ sơ cùng user |
| Một user một vai trò mỗi loại (R5) | `ux_user_roles_user_role_active` (unique `UserId`, `RoleId`) | Handler chỉ thêm 1 vai trò `Customer` |
| Mật khẩu 8–128, có chữ a–z và số (R3) | Không có (cột `password_hash` 512 ký tự lưu băm) | Validator (M4) |
| Mã đúng 6 chữ số, hạn 15 phút, tối đa 5 lần sai, 60 giây, 10 lần mỗi 24 giờ (R7–R10, R14) | Không có (không nằm trong PostgreSQL) | Script Lua trong Redis (mục 3.4) |
| Chỉ 1 mã còn hiệu lực cho 1 email (R8) | Không có | Script Lua ghi đè bản ghi |

### 3.3 Migration

- Có migration: **Không**.

### 3.4 Dữ liệu trong Redis (không phải PostgreSQL)

Key: `rallyhub:verify:{email}`, kiểu hash, một key cho mỗi email (đã chuẩn hóa).

| Trường | Kiểu | Ý nghĩa |
| --- | --- | --- |
| `hash` | chuỗi | Băm của `{email}:{mã}` |
| `sentAt` | số (ms Unix) | Lúc gửi mã hiện tại. Hạn: `now - sentAt <= 15 phút` |
| `attempts` | số | Số lần sai của mã hiện tại. Gửi mã mới thì về 0 |
| `state` | chuỗi | `active`, `cancelled` (sai lần thứ 5), `used` (xác thực xong) |
| `first` | số (ms Unix) | Lần gửi đầu tiên của cửa sổ 24 giờ |
| `count` | số | Số lần gửi trong cửa sổ 24 giờ |
| `last` | số (ms Unix) | Lần gửi gần nhất, để kiểm khoảng cách 60 giây |

TTL của key: 24 giờ kể từ `first`, đặt khi key được tạo. Các lần gửi sau không gia hạn, trừ khi key còn sống dưới 15 phút thì đặt lại thành 15 phút, để mã vừa gửi sống đủ hạn (R7). Cửa sổ đếm R10 tính bằng `first` nên không đổi.

**Script `issue`** (tham số: `now`, `hash`, khoảng cách 60000 ms, tối đa 10, cửa sổ 86400000 ms, hạn mã 900000 ms):

1. Nếu có `first` và `now - first >= cửa sổ`: xóa key (đếm lại từ 0).
2. Nếu có `last` và `now - last < khoảng cách`: trả `TooSoon`.
3. Nếu `count >= tối đa`: trả `TooMany`.
4. Ghi `hash`, `sentAt = now`, `attempts = 0`, `state = active`, `last = now`, `count = count + 1`, và `first = now` nếu chưa có. Nếu key vừa tạo thì `PEXPIRE` cửa sổ; nếu không và `PTTL` < hạn mã thì `PEXPIRE` hạn mã. Trả `Issued`.

`TooSoon` và `TooMany` đều trả về `IssueOutcome.Denied` cho nơi gọi (cùng M7).

**Script `attempt`** (tham số: `now`, `hash`, `passwordOk` (0 hoặc 1), tối đa 5, hạn 900000 ms):

1. Key không tồn tại: trả `NoCode`.
2. `state = used`: trả `AlreadyUsed`.
3. Không khớp (mật khẩu sai hoặc `hash` khác): `attempts += 1`; nếu `attempts >= 5` thì `state = cancelled`; trả `Wrong`.
4. Khớp mà `state = cancelled` hoặc `now - sentAt > 15 phút`: trả `Expired`.
5. Khớp: `state = used`, trả `Verified`.

## 4. State Diagram

```mermaid
stateDiagram-v2
    direction LR
    state "Tài khoản" as TK {
        [*] --> ChuaXacThuc: Đăng ký (R5)
        ChuaXacThuc --> DaXacThuc: Nhập đúng mật khẩu và mã (R13), hoặc đăng nhập Google (R19)
        DaXacThuc --> BiKhoa: Admin khóa (ngoài phạm vi)
    }
    state "Mã xác thực (hash Redis)" as MA {
        [*] --> active: Gửi mã
        active --> used: Xác thực thành công
        active --> cancelled: Sai lần thứ 5 (R14)
        active --> active: Gửi lại, mã mới thay mã cũ, attempts về 0 (R8)
        cancelled --> active: Gửi lại
        used --> [*]
    }
```

Trạng thái "Hết hạn" của US không lưu: `active` mà `now - sentAt > 15 phút` được xem là hết hạn khi kiểm.

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | Validator | `RegisterValidator`: email, mật khẩu, họ tên đều `NotEmpty` | `Identity.EmailRequired` (M1), `Identity.PasswordRequired` (M3), `Identity.FullNameInvalid` (M5) |
| R2 | Validator + Handler | Validator: `EmailAddress` và độ dài sau khi cắt tối đa 320. Handler: `Trim().ToLowerInvariant()` trước khi tra và lưu | `Identity.EmailInvalid` (M2) |
| R3 | Validator | Độ dài 8–128, regex có `[A-Za-z]` và `[0-9]`; chữ có dấu không khớp `[A-Za-z]` | `Identity.PasswordWeak` (M4) |
| R4 | Validator + Handler | Validator: `NotEmpty` (chuỗi toàn khoảng trắng cũng là trống), độ dài sau khi cắt tối đa 150. Handler lưu bản đã cắt | `Identity.FullNameInvalid` (M5) |
| R5 | `RegisterHandler` | `status = NotVerified`, đúng 1 `UserRole` của `RoleKey.Customer` (lấy qua `IRoleRepository.GetByKeyAsync`) | Không |
| R6 | `RegisterHandler` + Database | `GetByEmailAsync` có dòng: `Banned` thì M14, còn lại M6; không ghi gì, không xếp email. Đồng thời: `ux_users_email` | `Identity.EmailTaken` (M6), `Identity.RegistrationBanned` (M14) |
| R7 | Script `attempt` + `VerificationCodeSender` | Mã `RandomNumberGenerator.GetInt32(1_000_000)` định dạng `D6`. Hạn `now - sentAt <= 15 phút` | `Identity.VerificationCodeExpired` (M9) |
| R8 | Script `issue` | Ghi đè `hash`, đặt lại `sentAt`, `attempts`, `state` | `Identity.VerificationFailed` (M8) khi nhập mã cũ |
| R9 | Script `issue` | `now - last < 60000` thì từ chối. Lần đăng ký là lần `issue` đầu tiên | `Identity.CodeRequestTooMany` (M7) |
| R10 | Script `issue` | `count >= 10` trong cửa sổ 24 giờ từ `first` thì từ chối; `now - first >= 24 giờ` thì xóa key, đếm lại | `Identity.CodeRequestTooMany` (M7) |
| R11 | `VerificationCodeSender` | Một mẫu email tiếng Việt duy nhất, ghi mã và "15 phút" | Không |
| R12 | `IPostCommitActionQueue` | Việc gửi chạy sau commit, hàng đợi nuốt lỗi và ghi log. Script `issue` chạy trước khi gửi nên lần gửi lỗi vẫn tính lượt | Không |
| R13 | `VerifyEmailHandler` | `passwordOk = IPasswordHasher.Verify(mật khẩu, user.PasswordHash)`; script `attempt` trả `Verified` thì `Status = Verified`, `EmailVerifiedAt = now`, cấp phiên bằng `SessionIssuer` | `Identity.VerificationFailed` (M8) |
| R14 | Script `attempt` | Mỗi lần sai mật khẩu hoặc sai mã tăng `attempts`; lần 5 đặt `state = cancelled`. Email không có tài khoản: M8 | `Identity.VerificationFailed` (M8) |
| R15 | Script `attempt` | Xét khớp trước (bước 3), rồi mới xét hạn và `cancelled` (bước 4) | `Identity.VerificationFailed` (M8), `Identity.VerificationCodeExpired` (M9) |
| R16 | `VerifyEmailHandler` | Tra tài khoản trước: `Banned` thì M14, `Verified` thì M10, không gọi kho mã để so mã | `Identity.RegistrationBanned` (M14), `Identity.EmailAlreadyVerified` (M10) |
| R17 | `ResendVerificationHandler` | Không có tài khoản: M11; `Verified`: M10; `Banned`: M14; còn lại gọi `issue` (R8, R9, R10) | `Identity.EmailNotRegistered` (M11), `Identity.EmailAlreadyVerified` (M10), `Identity.RegistrationBanned` (M14), `Identity.CodeRequestTooMany` (M7) |
| R18 | `LoginHandler` (có sẵn) | Không sửa. Có test hồi quy (T31) | `Identity.EmailNotVerified` (M12) |
| R19 | `GoogleLoginHandler` (có sẵn) | Không sửa. Có test hồi quy (T31) | Không |
| R20 | 3 handler + `RedisVerificationCodeStore` | Bước đầu `EnsureAvailableAsync` (PING qua `RedisGuard`). Kho mã ném `VerificationStoreUnavailableException`, không có `catch` trong handler, nên rơi xuống `GlobalExceptionHandler` và `TransactionBehavior` rollback | `Common.Unexpected` (M15, HTTP 500) |

Thông báo US không có R riêng: M13 (mã không đúng 6 chữ số) do `VerifyEmailValidator`: `Matches("^[0-9]{6}$")` → `Identity.VerificationCodeInvalid`.

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/auth/register` | Công khai (khách chưa có tài khoản, chưa đăng nhập). `.RequireRateLimiting(RateLimitPolicies.Auth)` | Đăng ký, gửi mã đầu tiên | AC-01, AC-02, AC-03, AC-04, AC-05, AC-07, AC-08, AC-09, AC-16, AC-21 |
| POST | `/api/v1/auth/verify-email` | Công khai (người chưa có phiên đăng nhập). Rate limit như trên | Xác thực mã và đăng nhập ngay | AC-02, AC-05, AC-06, AC-08, AC-09, AC-10, AC-11, AC-12, AC-13, AC-14, AC-15, AC-16, AC-17, AC-18, AC-20, AC-21 |
| POST | `/api/v1/auth/resend-verification` | Công khai. Rate limit như trên | Gửi lại mã mới | AC-10, AC-14, AC-15, AC-16, AC-17, AC-18, AC-21 |

Các API cũ liên quan, không sửa: `POST /api/v1/auth/login` (AC-02, AC-06, AC-19, AC-20), `POST /api/v1/auth/google` (AC-07, AC-20), `GET /api/v1/auth/me` (AC-05, AC-06).

Quy ước chung (giữ nguyên cho mọi tính năng):

- Thành công có dữ liệu: **200** trả thẳng object (không bọc). Thành công không dữ liệu: **204**. Tạo mới: theo quyết định ở mục 2.3.
- Danh sách: `?page=&pageSize=` (mặc định 10, tối đa 100), trả `PagedResult<T>`. (Không có API danh sách ở TDD này.)
- Lỗi: `ProblemDetails` có `code`, `traceId`; lỗi validate thêm `errors[]` (mẫu JSON ở `docs/templates/README.md` mục 5).
- JSON camelCase. Thời điểm ISO 8601 có offset (lưu UTC). Ngày `yyyy-MM-dd`, giờ `HH:mm`. Tiền là số nguyên, đơn vị đồng.
- Đăng nhập bằng cookie HttpOnly; request ghi phải có `Origin` thuộc `Cors:AllowedOrigins`.

### 6.2 Chi tiết từng API

#### POST /api/v1/auth/register

**Mục đích:** Khách đăng ký bằng email, mật khẩu, họ tên; hệ thống tạo tài khoản chưa xác thực và gửi mã 6 chữ số qua email. **AC:** AC-01, AC-02, AC-03, AC-04, AC-05, AC-07, AC-08, AC-09, AC-16, AC-21. **Quy tắc:** R1–R12, R20.

**Quyền:** Công khai, không cần đăng nhập (khách chưa có tài khoản). Chống lạm dụng bằng `RateLimitPolicies.Auth` (429) và kiểm `Origin` (CSRF).

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| body | `email` | string | Có | Cắt khoảng trắng hai đầu, đổi chữ thường, tối đa 320 ký tự |
| body | `password` | string | Có | 8–128 ký tự, có chữ a–z hoặc A–Z và chữ số |
| body | `fullName` | string | Có | Cắt khoảng trắng hai đầu, 1–150 ký tự |

```json
{ "email": " An@Gmail.com ", "password": "caulong123", "fullName": "Nguyễn Văn An" }
```

**Validation** (lỗi trả 422 `Validation.Failed`, chi tiết trong `errors[]`)

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `email` | Không trống (sau khi cắt) | `Identity.EmailRequired` |
| `email` | Đúng định dạng email; tối đa 320 ký tự | `Identity.EmailInvalid` |
| `password` | Không trống | `Identity.PasswordRequired` |
| `password` | 8–128 ký tự, có `[A-Za-z]` và `[0-9]` | `Identity.PasswordWeak` |
| `fullName` | Sau khi cắt: không trống và tối đa 150 ký tự | `Identity.FullNameInvalid` |

**Xử lý**

1. Pipeline: log (không ghi nội dung vì `ISensitiveRequest`) → validate → ràng buộc → mở transaction.
2. `store.EnsureAvailableAsync`: Redis lỗi hoặc bộ ngắt Open thì ném `VerificationStoreUnavailableException` (M15, rollback). Làm trước mọi kiểm tra tài khoản (R20).
3. `email = Trim().ToLowerInvariant()`. `users.GetByEmailAsync(email)`: có dòng thì `Banned` trả `Identity.RegistrationBanned` (M14), còn lại trả `Identity.EmailTaken` (M6). Không ghi gì, không xếp email.
4. Lấy vai trò `Customer`. Tạo `User { Email, PasswordHash = hasher.Hash(password), Status = NotVerified }`, `Profile { FullName = đã cắt }`, `UserRoles { Customer }`. `users.Add(user)`.
5. `sender.SendAfterCommit(email)`: xếp việc "ghi mã (script `issue`) rồi gửi email" vào `IPostCommitActionQueue`.
6. Trả `Result.Success()`. `TransactionBehavior` gọi `SaveChanges`, `COMMIT`, rồi chạy hàng đợi (chạy với `CancellationToken.None`, nuốt lỗi). Hai request đồng thời cùng email: request thua bị `ux_users_email` chặn, `ConstraintViolationBehavior` đổi thành M6; hàng đợi của nó không chạy.

**Response 204**

Không có body. FE chuyển sang màn Nhập mã.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 403 | (Origin) `Common.OriginNotAllowed` | Origin không thuộc `Cors:AllowedOrigins` |
| 422 | `Validation.Failed` | Sai validation (M1, M2, M3, M4, M5), chi tiết trong `errors[]` |
| 409 | `Identity.EmailTaken` | Email đã thuộc một tài khoản (M6) |
| 403 | `Identity.RegistrationBanned` | Email của tài khoản bị khóa (M14) |
| 429 | `Common.RateLimited` | Quá giới hạn request của IP |
| 500 | `Common.Unexpected` | Redis không dùng được (M15) hoặc lỗi không lường trước |

Ví dụ lỗi:

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Email này đã được đăng ký.",
  "code": "Identity.EmailTaken",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as RegisterHandler
    participant S as IVerificationCodeStore
    participant R as UserRepository
    participant DB as PostgreSQL
    participant Q as PostCommitActionQueue
    participant M as IEmailSender
    C->>E: POST /api/v1/auth/register
    E->>E: Kiểm Origin và rate limit
    E->>P: Send(RegisterCommand)
    P->>P: Validate (sai → 422)
    P->>H: Handle
    H->>S: EnsureAvailableAsync (PING qua RedisGuard)
    alt Redis không dùng được (R20)
        S-->>H: ném VerificationStoreUnavailableException
        H-->>C: 500 Common.Unexpected (rollback)
    else Redis dùng được
        H->>R: GetByEmailAsync(email)
        R->>DB: SELECT users WHERE email
        alt email đã có tài khoản
            H-->>E: Result.Failure(EmailTaken hoặc RegistrationBanned)
            E-->>C: 409 hoặc 403 ProblemDetails
        else email mới
            H->>R: Add(User + Profile + Customer)
            H->>Q: Enqueue(ghi mã + gửi email)
            H-->>P: Result.Success
            P->>DB: SaveChanges + COMMIT
            alt ux_users_email vi phạm (đồng thời)
                P-->>C: 409 Identity.EmailTaken
            else commit xong
                P->>Q: RunAll
                Q->>S: Issue(email, băm mã)
                Q->>M: SendAsync(email chứa mã)
                Note over Q,M: Lỗi ở đây chỉ ghi log (R12)
                E-->>C: 204
            end
        end
    end
```

#### POST /api/v1/auth/verify-email

**Mục đích:** Khách nhập email, mật khẩu đã đặt và mã nhận qua email để kích hoạt tài khoản và được đăng nhập ngay. **AC:** AC-02, AC-05, AC-06, AC-08, AC-09, AC-10, AC-11, AC-12, AC-13, AC-14, AC-15, AC-16, AC-17, AC-18, AC-20, AC-21. **Quy tắc:** R13–R16, R20.

**Quyền:** Công khai (chưa có phiên). Rate limit `RateLimitPolicies.Auth`, kiểm `Origin`.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| body | `email` | string | Có | Như đăng ký |
| body | `password` | string | Có | Mật khẩu đã đặt lúc đăng ký |
| body | `code` | string | Có | Đúng 6 chữ số |

```json
{ "email": "an@gmail.com", "password": "caulong123", "code": "482913" }
```

**Validation** (lỗi trả 422 `Validation.Failed`, chi tiết trong `errors[]`)

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `email` | Không trống (sau khi cắt) | `Identity.EmailRequired` |
| `email` | Đúng định dạng; tối đa 320 ký tự | `Identity.EmailInvalid` |
| `password` | Không trống. Dài quá 128 ký tự không báo riêng: không khớp nên báo M8 | `Identity.PasswordRequired` |
| `code` | Không trống và khớp `^[0-9]{6}$` | `Identity.VerificationCodeInvalid` |

**Xử lý**

1. Pipeline: log (không ghi nội dung) → validate → ràng buộc → mở transaction.
2. `store.EnsureAvailableAsync`: lỗi thì M15 như đăng ký (R20).
3. `email` chuẩn hóa. `users.GetByEmailAsync(email)`: không có thì gọi `passwordHasher.Hash(password)` (cân bằng thời gian) rồi trả `Identity.VerificationFailed` (M8).
4. `Banned` thì trả `Identity.RegistrationBanned` (M14). `Verified` thì trả `Identity.EmailAlreadyVerified` (M10). Cả hai không so mật khẩu, không so mã (R16).
5. `passwordOk = user.PasswordHash is not null && hasher.Verify(password, user.PasswordHash)`.
6. `store.AttemptAsync(email, băm("{email}:{code}"), passwordOk, now)` (script `attempt`):
   - `Verified`: `user.Status = Verified`, `user.EmailVerifiedAt = now`, `sessionIssuer.IssueAsync(user, Guid.NewGuid())`, trả `Result.Success(session)`.
   - `Wrong`: trả `Identity.VerificationFailed` (M8).
   - `Expired`: trả `Identity.VerificationCodeExpired` (M9).
   - `NoCode`: `passwordOk` thì M9, ngược lại M8 (US D24).
   - `AlreadyUsed`: trả `Identity.EmailAlreadyVerified` (M10).
7. Thành công: `TransactionBehavior` lưu và commit. Endpoint gọi `SignIn` có sẵn để đặt cookie, trả `UserInfoResponse`.

**Response 200**

```json
{
  "id": "0b1f9d2e-7c1a-4f3e-9a3b-1c2d3e4f5a6b",
  "email": "an@gmail.com",
  "fullName": "Nguyễn Văn An",
  "avatarUrl": null,
  "roles": ["CUSTOMER"],
  "permissions": ["booking.create", "feedback.create", "owner_request.create"]
}
```

Kèm `Set-Cookie` (access token và refresh token, HttpOnly) như `POST /auth/login`. `permissions` là danh sách quyền hiện có của vai trò khách hàng trong `ReferenceDataSeeder`.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 403 | `Common.OriginNotAllowed` | Origin không thuộc `Cors:AllowedOrigins` |
| 422 | `Validation.Failed` | Sai validation (M1, M2, M3, M13) |
| 401 | `Identity.VerificationFailed` | Sai email, mật khẩu hoặc mã; email không có tài khoản (M8) |
| 400 | `Identity.VerificationCodeExpired` | Đúng mật khẩu và mã nhưng mã hết hạn hoặc bị hủy; hoặc mất dữ liệu mã mà đúng mật khẩu (M9) |
| 409 | `Identity.EmailAlreadyVerified` | Tài khoản đã xác thực, hoặc mã đã dùng bởi lần xác thực đồng thời khác (M10) |
| 403 | `Identity.RegistrationBanned` | Tài khoản bị khóa (M14) |
| 429 | `Common.RateLimited` | Quá giới hạn request của IP |
| 500 | `Common.Unexpected` | Redis không dùng được (M15) |

Ví dụ lỗi:

```json
{
  "title": "Unauthorized",
  "status": 401,
  "detail": "Email, mật khẩu hoặc mã xác thực không đúng.",
  "code": "Identity.VerificationFailed",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as VerifyEmailHandler
    participant S as IVerificationCodeStore
    participant R as UserRepository
    participant I as SessionIssuer
    participant DB as PostgreSQL
    C->>E: POST /api/v1/auth/verify-email
    E->>E: Kiểm Origin và rate limit
    E->>P: Send(VerifyEmailCommand)
    P->>P: Validate (sai → 422)
    P->>H: Handle
    H->>S: EnsureAvailableAsync
    alt Redis không dùng được (R20)
        H-->>C: 500 Common.Unexpected
    else Redis dùng được
        H->>R: GetByEmailAsync(email)
        R->>DB: SELECT users WHERE email
        alt không có tài khoản
            H->>H: hasher.Hash (cân bằng thời gian)
            H-->>E: Failure(VerificationFailed)
            E-->>C: 401 ProblemDetails
        else Banned hoặc Verified (R16)
            H-->>E: Failure(RegistrationBanned hoặc EmailAlreadyVerified)
            E-->>C: 403 hoặc 409 ProblemDetails
        else chưa xác thực
            H->>H: passwordOk = hasher.Verify
            H->>S: AttemptAsync(email, băm mã, passwordOk, now)
            alt Wrong hoặc NoCode (sai mật khẩu)
                H-->>E: Failure(VerificationFailed)
                E-->>C: 401
            else Expired hoặc NoCode (đúng mật khẩu)
                H-->>E: Failure(VerificationCodeExpired)
                E-->>C: 400
            else AlreadyUsed
                H-->>E: Failure(EmailAlreadyVerified)
                E-->>C: 409
            else Verified
                H->>H: Status = Verified, EmailVerifiedAt = now
                H->>I: IssueAsync(user)
                H-->>P: Result.Success(session)
                P->>DB: SaveChanges + COMMIT
                E->>E: SignIn: đặt cookie
                E-->>C: 200 UserInfoResponse
            end
        end
    end
```

#### POST /api/v1/auth/resend-verification

**Mục đích:** Khách chưa xác thực xin mã mới khi mã cũ hết hạn hoặc không nhận được. **AC:** AC-10, AC-14, AC-15, AC-16, AC-17, AC-18, AC-21. **Quy tắc:** R8, R9, R10, R17, R20.

**Quyền:** Công khai. Rate limit `RateLimitPolicies.Auth`, kiểm `Origin`.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| body | `email` | string | Có | Như đăng ký |

```json
{ "email": "an@gmail.com" }
```

**Validation** (lỗi trả 422 `Validation.Failed`, chi tiết trong `errors[]`)

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `email` | Không trống (sau khi cắt) | `Identity.EmailRequired` |
| `email` | Đúng định dạng; tối đa 320 ký tự | `Identity.EmailInvalid` |

**Xử lý**

1. Pipeline: log → validate → ràng buộc → mở transaction.
2. `store.EnsureAvailableAsync`: lỗi thì M15 (R20).
3. `email` chuẩn hóa. `users.GetByEmailAsync(email)`: không có thì `Identity.EmailNotRegistered` (M11). `Banned` thì `Identity.RegistrationBanned` (M14). `Verified` thì `Identity.EmailAlreadyVerified` (M10).
4. `sender.ResendAsync(email)`: chạy script `issue` ngay. Bị từ chối (dưới 60 giây hoặc đủ 10 lần) thì trả `Identity.CodeRequestTooMany` (M7), không gửi email.
5. Được phép: xếp việc gửi email vào `IPostCommitActionQueue`, trả `Result.Success()`. Mã cũ đã bị thay (R8).

**Response 204**

Không có body.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 403 | `Common.OriginNotAllowed` | Origin không thuộc `Cors:AllowedOrigins` |
| 422 | `Validation.Failed` | Sai validation (M1, M2) |
| 404 | `Identity.EmailNotRegistered` | Email chưa có tài khoản (M11) |
| 409 | `Identity.EmailAlreadyVerified` | Tài khoản đã xác thực, kể cả tài khoản Google (M10) |
| 403 | `Identity.RegistrationBanned` | Tài khoản bị khóa (M14) |
| 400 | `Identity.CodeRequestTooMany` | Chưa đủ 60 giây hoặc đủ 10 lần trong 24 giờ (M7) |
| 429 | `Common.RateLimited` | Quá giới hạn request của IP |
| 500 | `Common.Unexpected` | Redis không dùng được (M15) |

Ví dụ lỗi:

```json
{
  "title": "Bad Request",
  "status": 400,
  "detail": "Bạn đã yêu cầu mã quá nhiều lần. Vui lòng thử lại sau.",
  "code": "Identity.CodeRequestTooMany",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as ResendVerificationHandler
    participant S as IVerificationCodeStore
    participant R as UserRepository
    participant Q as PostCommitActionQueue
    participant M as IEmailSender
    participant DB as PostgreSQL
    C->>E: POST /api/v1/auth/resend-verification
    E->>E: Kiểm Origin và rate limit
    E->>P: Send(ResendVerificationCommand)
    P->>P: Validate (sai → 422)
    P->>H: Handle
    H->>S: EnsureAvailableAsync
    alt Redis không dùng được (R20)
        H-->>C: 500 Common.Unexpected
    else Redis dùng được
        H->>R: GetByEmailAsync(email)
        R->>DB: SELECT users WHERE email
        alt không có, Verified hoặc Banned
            H-->>E: Failure(EmailNotRegistered, EmailAlreadyVerified hoặc RegistrationBanned)
            E-->>C: 404, 409 hoặc 403 ProblemDetails
        else chưa xác thực
            H->>S: Issue(email, băm mã mới, now)
            alt bị từ chối (60 giây hoặc 10 lần)
                H-->>E: Failure(CodeRequestTooMany)
                E-->>C: 400 ProblemDetails
            else được phép
                H->>Q: Enqueue(gửi email chứa mã)
                H-->>P: Result.Success
                P->>DB: COMMIT
                P->>Q: RunAll
                Q->>M: SendAsync
                E-->>C: 204
            end
        end
    end
```

## 7. Activity Diagram

Luồng xác thực mã (nhiều nhánh, thứ tự M8 trước M9 theo R15):

```mermaid
flowchart TD
    A[Nhận email, mật khẩu, mã] --> B{Redis dùng được?}
    B -- Không --> M15[500 M15, không đổi gì]
    B -- Có --> C{Có tài khoản?}
    C -- Không --> M8a[M8]
    C -- Có --> D{Trạng thái}
    D -- Banned --> M14[M14]
    D -- Verified --> M10a[M10]
    D -- NotVerified --> E[Script attempt: so mật khẩu và mã]
    E --> F{Có bản ghi mã?}
    F -- Không --> G{Mật khẩu đúng?}
    G -- Có --> M9a[M9]
    G -- Không --> M8b[M8]
    F -- Có --> H{state = used?}
    H -- Có --> M10b[M10]
    H -- Không --> I{Mật khẩu và mã khớp?}
    I -- Không --> J["attempts + 1, đủ 5 thì cancelled"] --> M8c[M8]
    I -- Có --> K{cancelled hoặc quá 15 phút?}
    K -- Có --> M9b[M9]
    K -- Không --> L["state = used, tài khoản Verified, cấp phiên"] --> OK[200 + cookie]
```

## 8. Error Codes

Mã lỗi MỚI. M1, M2, M3 (`Identity.EmailRequired`, `Identity.EmailInvalid`, `Identity.PasswordRequired`), M6 (`Identity.EmailTaken`), M12 (`Identity.EmailNotVerified`) và M15 (`Common.Unexpected`) đã có, dùng lại. Đăng nhập (mật khẩu, Google) bằng tài khoản bị khóa vẫn dùng `Identity.AccountBanned` ("Tài khoản này đã bị khóa."), không đổi.

| Code | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`) | Tiếng Anh (`ErrorMessages.resx`) | Thông báo US | API |
| --- | --- | --- | --- | --- | --- |
| `Identity.PasswordWeak` | 422 | Mật khẩu phải dài 8 đến 128 ký tự, có ít nhất 1 chữ cái không dấu và 1 chữ số. | Password must be 8 to 128 characters long and contain at least one unaccented letter and one digit. | M4 | register |
| `Identity.FullNameInvalid` | 422 | Vui lòng nhập họ tên, tối đa 150 ký tự. | Please enter your full name, up to 150 characters. | M5 | register |
| `Identity.CodeRequestTooMany` | 400 | Bạn đã yêu cầu mã quá nhiều lần. Vui lòng thử lại sau. | You have requested codes too many times. Please try again later. | M7 | resend-verification |
| `Identity.VerificationFailed` | 401 | Email, mật khẩu hoặc mã xác thực không đúng. | The email, password or verification code is incorrect. | M8 | verify-email |
| `Identity.VerificationCodeExpired` | 400 | Mã xác thực đã hết hạn. Vui lòng gửi lại mã. | The verification code has expired. Please request a new code. | M9 | verify-email |
| `Identity.EmailAlreadyVerified` | 409 | Email đã được xác thực. Vui lòng đăng nhập. | This email is already verified. Please sign in. | M10 | verify-email, resend-verification |
| `Identity.EmailNotRegistered` | 404 | Email chưa được đăng ký. | This email is not registered. | M11 | resend-verification |
| `Identity.VerificationCodeInvalid` | 422 | Mã xác thực gồm 6 chữ số. | The verification code must be 6 digits. | M13 | verify-email |
| `Identity.RegistrationBanned` | 403 | Tài khoản này đã bị khóa. Vui lòng đăng ký bằng tài khoản khác. | This account has been banned. Please register with another account. | M14 | register, verify-email, resend-verification |

Ghi chú:

- Khai báo trong `IdentityErrors.cs` dạng `Error.Validation` (M4, M5, M13), `Error.Failure` (M7, M9), `Error.Unauthorized` (M8), `Error.Conflict` (M10), `Error.NotFound` (M11), `Error.Forbidden` (M14).
- `ErrorMessagesTests.AllCodes()` quét mọi trường `Error` của `IdentityErrors` bằng reflection nên tự nhận 9 mã mới; test `Every_code_has_english_and_vietnamese` chạy cho cả 9 mã.
- Lỗi do validator sinh không dùng `{0}`.

## 9. Concurrency & Transaction

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| Bấm Đăng ký 2 lần, lần 2 tới sau khi lần 1 xong | `GetByEmailAsync` thấy dòng của lần 1 | Lần 2 báo M6. 1 tài khoản, 1 email |
| 2 lần đăng ký cùng email mới tới cùng lúc | `ux_users_email` (unique); `ConstraintViolationBehavior` đổi thành `Identity.EmailTaken`; hàng đợi sau commit của request thua không chạy | 1 thành công, 1 báo M6. 1 tài khoản, 1 email, 1 mã |
| Mất mạng sau khi đăng ký thành công, gửi lại form | Như dòng 1 | M6. Dùng mã đã nhận, hoặc bấm Gửi lại |
| Bấm Xác thực 2 lần, hoặc 2 thiết bị cùng xác thực | Script `attempt` chạy nguyên tử: lần đầu đặt `state = used` và trả `Verified`; lần sau trả `AlreadyUsed` | 1 lần được đăng nhập, lần kia báo M10 |
| Bấm Gửi lại 2 lần, hoặc 2 thiết bị cùng gửi lại | Script `issue` nguyên tử: lần sau thấy `last` còn dưới 60 giây | 1 lần gửi được mã, lần kia báo M7. Chỉ mã của lần thành công nằm trong Redis |
| Xác thực và đăng nhập Google cùng email cùng lúc | Không khóa. EF chỉ ghi cột đã đổi: cả hai cùng đặt `status = Verified`, riêng Google đặt `password_hash = null` | Cả hai được đăng nhập. Kết quả cuối giống R19: đã xác thực, chỉ còn đăng nhập Google |
| Redis mất dữ liệu (khởi động lại) | Script `attempt` trả `NoCode` | Đúng mật khẩu: M9, bấm Gửi lại. Sai mật khẩu: M8. Số lần gửi 24 giờ có thể đếm lại từ 0 |
| Redis không dùng được | `EnsureAvailableAsync` ném `VerificationStoreUnavailableException` | M15, không đổi gì (rollback) |

Không khóa dòng (`FOR NO KEY UPDATE`): TDD này không đặt sân, không đụng tiền, ADR-007 không áp dụng. Ranh giới transaction: một command một transaction (`TransactionBehavior`). Thứ tự khóa không áp dụng (không khóa nhiều dòng).

## 10. Test Plan

Test gắn `[Trait("Spec", "TDD-IDENTITY-001/Txx")]`. Unit: handler với repository, kho mã và gửi email giả; `AdvanceableTimeProvider` tua giờ. Integration: HTTP thật + PostgreSQL + Redis (Testcontainers), `IEmailSender` và `TimeProvider` thay bằng bản giả có đọc được mã.

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-03, R1, R2, R4, `Identity.EmailRequired`, `Identity.EmailInvalid`, `Identity.PasswordRequired`, `Identity.FullNameInvalid` | Unit | `RegisterValidator`; Theory: thiếu email, email "an@", email 321 ký tự, thiếu mật khẩu, họ tên "   ", họ tên 151 ký tự | Validate | Lần lượt báo `EmailRequired`, `EmailInvalid`, `EmailInvalid`, `PasswordRequired`, `FullNameInvalid`, `FullNameInvalid`, mỗi ca đúng 1 lỗi đúng trường |
| T02 | AC-04, R3, `Identity.PasswordWeak` | Unit | `RegisterValidator`; Theory mật khẩu: "cau1", "12345678", "abcdefgh", "đđđđđđđ1", 129 ký tự có chữ và số | Validate | Cả 5 báo `PasswordWeak`. "caulong1" và 128 ký tự hợp lệ không có lỗi. Thêm: email " An@Gmail.com " và họ tên "  An  " qua validate (R2, R4) |
| T03 | AC-02, AC-05, AC-06, R2, R4, R5 | Unit | Email mới; vai trò `Customer` có trong `FakeRoleRepository` | `RegisterHandler` với email " An@Gmail.com ", họ tên "  Nguyễn Văn An  " | Thành công; 1 `User` được `Add`: `Email = "an@gmail.com"`, `Status = NotVerified`, `PasswordHash` khác mật khẩu và `Verify` đúng, `Profile.FullName = "Nguyễn Văn An"`, đúng 1 `UserRole` là `Customer` |
| T04 | AC-07, R6, `Identity.EmailTaken`, `Identity.RegistrationBanned` | Unit | Tài khoản có sẵn: NotVerified, Verified, Verified bằng Google (không mật khẩu), Banned | `RegisterHandler` cho từng email | 3 tài khoản đầu: `Identity.EmailTaken`. Banned: `Identity.RegistrationBanned`. Không có `User` mới được `Add`, không việc nào được xếp vào hàng đợi |
| T05 | AC-21, R20 | Unit | `FakeVerificationCodeStore` ném `VerificationStoreUnavailableException` ở `EnsureAvailableAsync`; email đã có tài khoản | `RegisterHandler` | Ném `VerificationStoreUnavailableException` (không phải `EmailTaken`); không `GetByEmailAsync`, không `Add`, không xếp việc |
| T06 | AC-01, AC-16, R7, R11, R12 | Unit | Email mới; đăng ký xong, chạy `RunAllAsync` của hàng đợi thật | Gửi: (a) `CapturingEmailSender` bình thường; (b) `CapturingEmailSender` ném lỗi | (a) Có 1 email gửi tới email đã chuẩn hóa, chủ đề và nội dung tiếng Việt, có mã 6 chữ số khớp mã đã băm gửi vào kho, có "15 phút". (b) `RunAllAsync` không ném, kho mã vẫn nhận 1 lần `Issue` (lần gửi lỗi vẫn tính lượt) |
| T07 | AC-13, `Identity.VerificationCodeInvalid`, `Identity.EmailRequired`, `Identity.EmailInvalid`, `Identity.PasswordRequired` | Unit | `VerifyEmailValidator`; Theory mã: "", "12a456", "12345", "1234567"; thêm thiếu email, "an@", thiếu mật khẩu | Validate | Mã sai: `VerificationCodeInvalid`. Còn lại: `EmailRequired`, `EmailInvalid`, `PasswordRequired`. Mã "000123" hợp lệ |
| T08 | AC-06, R13 | Unit | Tài khoản NotVerified mật khẩu "caulong123"; kho mã trả `Verified` | `VerifyEmailHandler` với đúng mật khẩu | Thành công; `Status = Verified`; `EmailVerifiedAt = now` (`AdvanceableTimeProvider`); trả `SessionResponse` có 1 vai trò `CUSTOMER`; kho mã nhận `passwordOk = true` và băm của `"an@gmail.com:482913"` |
| T09 | AC-10, AC-11, AC-12, R14, R15, `Identity.VerificationFailed`, `Identity.VerificationCodeExpired`, `Identity.EmailAlreadyVerified` | Unit | Tài khoản NotVerified; kho mã trả lần lượt (Theory): `Wrong`; `Expired` + đúng mật khẩu; `NoCode` + đúng mật khẩu; `NoCode` + sai mật khẩu; `AlreadyUsed` | `VerifyEmailHandler` | `Wrong` → `VerificationFailed`; `Expired` → `VerificationCodeExpired`; `NoCode` đúng mật khẩu → `VerificationCodeExpired`; `NoCode` sai mật khẩu → `VerificationFailed`; `AlreadyUsed` → `EmailAlreadyVerified`. Sai mật khẩu: kho mã nhận `passwordOk = false`. Tài khoản vẫn `NotVerified` |
| T10 | AC-17, AC-18, R14, R16, `Identity.EmailAlreadyVerified`, `Identity.RegistrationBanned` | Unit | Tài khoản Verified; tài khoản Google; tài khoản Banned; email không có tài khoản | `VerifyEmailHandler` | Verified và Google: `EmailAlreadyVerified`. Banned: `RegistrationBanned`. Cả 3: kho mã không bị gọi `AttemptAsync`. Không có tài khoản: `VerificationFailed` và `IPasswordHasher.Hash` được gọi |
| T11 | AC-14, AC-17, AC-18, R8, R9, R10, R17, `Identity.EmailNotRegistered`, `Identity.CodeRequestTooMany`, `Identity.EmailAlreadyVerified`, `Identity.RegistrationBanned` | Unit | Email không có tài khoản; Verified; Google; Banned; NotVerified với kho mã trả `Issued`; NotVerified với kho mã trả `Denied` | `ResendVerificationHandler` | Không có: `EmailNotRegistered`. Verified và Google: `EmailAlreadyVerified`. Banned: `RegistrationBanned`. `Issued`: thành công, 1 email xếp hàng sau commit. `Denied`: `CodeRequestTooMany`, không email |
| T12 | AC-21, R20 | Unit | Kho mã ném `VerificationStoreUnavailableException` ở `EnsureAvailableAsync`; email chưa có tài khoản | `VerifyEmailHandler` và `ResendVerificationHandler` | Cả hai ném `VerificationStoreUnavailableException` (không phải `VerificationFailed` hay `EmailNotRegistered`); không đọc tài khoản |
| T13 | AC-12, R7, R15 | Integration | `RedisVerificationCodeStore` + Redis thật; `AdvanceableTimeProvider`; `Issue` lúc 08:00 | `Attempt` đúng mã lúc 08:14; ở lần khác `Attempt` đúng lúc 08:15; `Attempt` đúng lúc 08:16; `Attempt` sai mã lúc 08:16 | 08:14 và 08:15 (đúng giờ): `Verified`. 08:16 đúng mã: `Expired`. 08:16 sai mã: `Wrong` |
| T14 | AC-14, R8 | Integration | `Issue` mã A lúc 08:00, `Issue` mã B lúc 08:02 | `Attempt` mã A (đúng mật khẩu), rồi `Attempt` mã B | Mã A: `Wrong`; mã B: `Verified`. `attempts` về 0 sau lần gửi lại |
| T15 | AC-14, R9 | Integration | `Issue` lúc 08:00:00 | `Issue` lúc 08:00:30; `Issue` lúc 08:01:00 | Lần 08:00:30: `Denied`, bản ghi cũ giữ nguyên (`Attempt` mã cũ vẫn `Verified`) ở một ca riêng; lần 08:01:00: `Issued` |
| T16 | AC-15, R10 | Integration | `Issue` lúc 08:00 (lần 1), rồi mỗi 60 giây tới lần 10 lúc 08:09 | `Issue` lần 11 lúc 10:05; `Issue` lúc 08:00 hôm sau | Lần 11: `Denied`. 08:00 hôm sau: `Issued`, `count` đếm lại từ 1 |
| T17 | AC-10, AC-11, R14, R15 | Integration | `Issue`; sai mật khẩu 2 lần rồi sai mã 3 lần (mỗi lần `Attempt` trả `Wrong`) | `Attempt` lần 6 đúng cả hai; `Issue` mã mới; `Attempt` mã mới đúng | Lần 6: `Expired` (mã bị hủy). Sau `Issue` mới: `Verified` |
| T18 | AC-12, R15, US D24 | Integration | Chưa `Issue` cho email (hoặc xóa key); sau đó `Issue` rồi xác thực xong | `Attempt` khi chưa có key; `Attempt` lần 2 sau khi đã `Verified` | Chưa có key: `NoCode`. Lần 2: `AlreadyUsed` |
| T19 | AC-21, R20 | Integration | `RedisVerificationCodeStore` trên container Redis riêng, đã gọi 1 lệnh để tạo kết nối, rồi `StopAsync` | `EnsureAvailableAsync`, `IssueAsync`, `AttemptAsync` | Cả 3 ném `VerificationStoreUnavailableException` (không ném `RedisUnavailableException`) |
| T20 | Mục 9, R8, R9, R14 | Integration | Redis thật; email chưa có bản ghi | 20 luồng cùng `Issue` một lúc; riêng, sau `Issue`, 20 luồng cùng `Attempt` đúng | Đúng 1 `Issued` trong 20; đúng 1 `Verified`, 19 `AlreadyUsed` |
| T21 | AC-01, R5, R7, R11 | Integration | `RegisterApiFactory`, `CapturingEmailSender` | `POST /auth/register` an@gmail.com, "caulong123", "Nguyễn Văn An" | 204. DB: 1 `users` `NotVerified`, vai trò đúng 1 là `Customer`. Có 1 email tới an@gmail.com, tiếng Việt, mã 6 chữ số, ghi "15 phút" |
| T22 | AC-02, R2, R6 | Integration | Như T21 | Đăng ký " An@Gmail.com ", xác thực bằng mã trong email, đăng xuất, đăng nhập "an@gmail.com" "caulong123"; rồi đăng ký lại "an@gmail.com" | Đăng nhập: 200. Đăng ký lại: 409 `Identity.EmailTaken`, không email mới |
| T23 | AC-05, AC-06, R4, R5, R13 | Integration | Đăng ký họ tên "  Nguyễn Văn An  " | `POST /auth/verify-email` đúng; `GET /auth/me` bằng cookie vừa nhận; đăng xuất; đăng nhập bằng mật khẩu | verify 200 kèm cookie; `me` có `fullName = "Nguyễn Văn An"`, `roles = ["CUSTOMER"]`; DB `Verified`, `email_verified_at` có giá trị; đăng nhập 200 |
| T24 | AC-08, AC-09, R6, R13, R14 | Integration | An đăng ký "caulong123" "Nguyễn Văn An" lúc 08:00 | (a) 08:02 An đăng ký lại cùng email với "caulong456", "An Nguyễn"; xác thực "caulong123" + mã 08:00. (b) Ca riêng: Bình đăng ký an@gmail.com "binh1234"; An đăng ký → 409; An gửi lại; An xác thực "caulong123" + mã đúng | (a) 409 `EmailTaken`, không email mới; xác thực 200, `fullName` vẫn "Nguyễn Văn An". (b) 409; gửi lại 204; xác thực 401 `Identity.VerificationFailed`, tài khoản vẫn `NotVerified` |
| T25 | AC-07, R6, `Identity.RegistrationBanned` | Integration | 3 tài khoản: `Verified` mật khẩu, Google, `Banned` (qua `AddUserAsync`) | Đăng ký bằng từng email | Verified và Google: 409 `Identity.EmailTaken`. Banned: 403 `Identity.RegistrationBanned`. Không email nào gửi; chủ 2 tài khoản chưa bị khóa vẫn đăng nhập như trước |
| T26 | AC-03, AC-04, AC-13, R1, R3, `Identity.PasswordWeak`, `Identity.FullNameInvalid`, `Identity.VerificationCodeInvalid` | Integration | `RegisterApiFactory` | Đăng ký lần lượt thiếu email, "an@", 321 ký tự, thiếu mật khẩu, họ tên "   ", họ tên 151; mật khẩu "cau1" và 4 mật khẩu yếu khác; "caulong1"; xác thực với mã "", "12a456", "12345" | Mã lỗi `errors[].code` lần lượt M1, M2, M2, M3, M5, M5; 5 mật khẩu yếu đều 422 `PasswordWeak`; "caulong1" đăng ký 204; 3 lần xác thực 422 `VerificationCodeInvalid`. Các ca lỗi: không có `users` mới, không email nào |
| T27 | AC-10, AC-11, AC-12, R14, R15 | Integration | Đăng ký, nhận mã lúc 08:00; `AdvanceableTimeProvider` | (a) Sai mã 5 lần, lần 6 đúng, rồi gửi lại và xác thực mã mới. (b) Sai mật khẩu 2 lần, sai mã 3 lần, lần 6 đúng cả hai. (c) 08:16 sai mã, rồi đúng cả hai | (a) 5 lần 401 `VerificationFailed`; lần 6 400 `VerificationCodeExpired`; gửi lại 204; mã mới 200. (b) lần 6 400 `VerificationCodeExpired`. (c) sai mã 401; đúng cả hai 400 |
| T28 | AC-14, AC-15, R8, R9, R10 | Integration | Đăng ký 08:00 | (a) Gửi lại sau 30 giây; sau 60 giây; xác thực mã đăng ký; xác thực mã mới. (b) Gửi lại 9 lần cách nhau ít nhất 60 giây tới 10:00, gửi lại lúc 10:05, gửi lại lúc 08:00 hôm sau | (a) 400 `CodeRequestTooMany`; 204 + email mới; mã đăng ký 401; mã mới 200. (b) 9 lần 204; lúc 10:05 400, không email mới; hôm sau 204 và xác thực được |
| T29 | AC-16, R9, R12 | Integration | `CapturingEmailSender` đặt chế độ ném lỗi | Đăng ký; 30 giây sau gửi lại; bật lại gửi email; sau 60 giây từ lúc đăng ký gửi lại; xác thực bằng mã | Đăng ký 204; gửi lại lúc 30 giây: 400 `CodeRequestTooMany` (lần gửi lỗi đã tính lượt); sau 60 giây 204, có email; xác thực 200 |
| T30 | AC-17, AC-18, R16, R17, `Identity.EmailAlreadyVerified`, `Identity.EmailNotRegistered` | Integration | Tài khoản Verified; Google; Banned; email chưa có | `verify-email` và `resend-verification` cho từng email | Verified và Google: cả 2 API 409 `EmailAlreadyVerified`. Banned: cả 2 API 403 `RegistrationBanned`. Chưa có: resend 404 `EmailNotRegistered`, verify 401 `VerificationFailed` |
| T31 | AC-19, AC-20, R18, R19 | Integration | Đăng ký "caulong123", chưa xác thực | (a) `POST /auth/login` đúng mật khẩu; đăng nhập sai mật khẩu; xác thực bằng mã đã nhận. (b) Ca riêng: đăng nhập Google cùng email; đăng nhập "caulong123"; xác thực bằng mã đã nhận | (a) 403 `Identity.EmailNotVerified`, không email mới; sai mật khẩu 401 `InvalidCredentials`; xác thực 200. (b) Google 200; login 401 `InvalidCredentials`; xác thực 409 `EmailAlreadyVerified` |
| T32 | AC-21, R20 | Integration | `RegisterApiFactory` (`Redis:BreakSeconds = 2`); đã đăng ký 1 tài khoản (làm nóng kết nối Redis, tài khoản này còn NotVerified) | `PauseRedisAsync`; đăng ký email mới; đăng ký email đã có; verify; resend; `UnpauseRedisAsync`, chờ có điều kiện (tối đa 60 giây, thử đăng ký mới mỗi 1 giây; lần hồi phục đo được trên CI của TDD-PLATFORM-001 là 23 giây) | Cả 4 gọi: 500 `Common.Unexpected`, đăng ký email mới không tạo `users`, không email. Sau khi hồi phục: đăng ký email mới 204 |
| T33 | Mục 9, R6, R8, R9, R13 | Integration | `RegisterApiFactory` | (a) 2 `register` cùng email mới cùng lúc. (b) 2 `verify-email` đúng cùng lúc. (c) 2 `resend-verification` cùng lúc | (a) 1 là 204, 1 là 409 `EmailTaken`; 1 `users`, 1 email. (b) 1 là 200, 1 là 409 `EmailAlreadyVerified`. (c) 1 là 204, 1 là 400 `CodeRequestTooMany`; chỉ mã của lần 204 xác thực được |
| T34 | Mục 2.3 (giới hạn IP), `Common.RateLimited` | Integration | Factory con đặt `RateLimiting:AuthPerMinute = 3` | Gọi mỗi route 4 lần liên tiếp (route nào cũng chung giới hạn IP cho group có policy) | Lần vượt giới hạn trả 429 `Common.RateLimited` cho cả 3 route |
| T35 | AC-01, R11 | Integration | Mailpit bắt buộc đăng nhập (`MP_SMTP_AUTH=user:pass`, `MP_SMTP_AUTH_ALLOW_INSECURE=1`) | `SmtpEmailSender.SendAsync` với `UserName`, `Password` đúng; với `UserName` trống | Đúng: Mailpit nhận 1 email. Trống: ném lỗi, Mailpit không có email |
| T36 | R7, R10 | Integration | Redis thật; đã `Issue` 1 lần, key còn sống 10 phút; Theory: mã xác thực, mã đặt lại | `Issue` lần 2 | `Issued`; key còn sống 15 phút; `count` là 2 |

Phủ: AC-01 đến AC-21, R1 đến R20 (R18, R19 qua T31, là test hồi quy), 9 mã lỗi mới (mỗi mã có test hành vi ở trên và test song ngữ của `ErrorMessagesTests`).

## 11. External API

Dịch vụ ngoài duy nhất: SMTP qua `IEmailSender` (`SmtpEmailSender`) có sẵn.

- Gửi: một email HTML tiếng Việt. Tiêu đề: "Mã xác thực tài khoản RallyHub". Nội dung: chào, mã 6 chữ số, "Mã có hiệu lực trong 15 phút", dòng bỏ qua nếu không phải bạn.
- Lỗi SMTP: `PostCommitActionQueue` bắt và ghi log (R12). Không có retry.
- Cấu hình môi trường thật: `Mail:Host`, `Mail:Port`, `Mail:UseSsl = true` (STARTTLS), `Mail:UserName`, `Mail:Password`. Mật khẩu chỉ đặt qua biến môi trường.
- Test API thay bằng `CapturingEmailSender`; riêng T35 gửi qua Mailpit.

Redis (kho mã) là hạ tầng nội bộ; xem mục 3.4. Cần Redis hỗ trợ lệnh `EVAL` (Redis 7 trong Testcontainers đã có).

## 12. Rủi ro & câu hỏi

Không còn câu hỏi mở cần leader quyết định trước khi code.

| # | Nội dung | Trạng thái |
| --- | --- | --- |
| 1 | `AuthPerMinute` mặc định 5 mỗi IP mỗi phút. Nhiều người dùng chung một IP (mạng công ty, NAT) có thể bị 429 khi đăng ký cùng lúc. Cùng hạn chế với `login`, `google` hiện có | Chấp nhận, ghi nhận |
| 2 | US dẫn ADR-009 (R5, D1) nhưng `docs/decisions/` trên nhánh này chỉ có ADR-001 đến ADR-008; ADR-009 nằm ở nhánh `feature/favorite-facility`. Quy tắc R5 trong US đã đủ rõ để code, nên không chặn | Leader xác nhận ADR-009 sẽ vào `develop` |
| 3 | Mã đã đặt `used` trong Redis nhưng commit PostgreSQL thất bại: tài khoản vẫn chưa xác thực, mã không dùng lại được | Người dùng gửi lại mã (R17); ghi nhận |
| 4 | Redis chết đúng giữa `PING` và commit đăng ký: tài khoản có, chưa có mã, không có email | Người dùng bấm Gửi lại (R17); ghi nhận. Khoảng này rất ngắn |
| 5 | `appsettings.json` hiện để `UseSsl: false`, `UserName` trống. Môi trường triển khai chưa đặt cấu hình `Mail` thật thì không ai nhận được mã, và API vẫn báo thành công (R12). Dấu hiệu duy nhất là log "A post-commit action failed" | Leader đặt biến môi trường `Mail__*` và thử gửi 1 email thật trước khi mở tính năng |
| 6 | M15 trả 500 qua `GlobalExceptionHandler`, ghi 1 log lỗi cho mỗi request khi Redis chết (bộ ngắt Open thì lỗi tới nhanh nhưng vẫn ghi log) | Chấp nhận; xem lại nếu log ồn |
| 7 | Băm `SHA256(email:mã)` chỉ có 1 triệu khả năng: ai đọc được Redis tìm lại mã được. Giảm nhẹ: mã chỉ dùng được 15 phút, 5 lần sai, chỉ dùng được cùng mật khẩu đã đặt (R13) | Chấp nhận |
| 8 | Nhiều instance của app: `now` lấy từ đồng hồ từng instance; lệch đồng hồ vài giây làm sai R9, R7 vài giây | Chấp nhận; giữ đồng bộ NTP |
| 9 | `JwtTokenService` lấy giờ từ `TimeProvider`, còn bước kiểm JWT dùng đồng hồ hệ thống. Sau khi tua giờ, cookie cấp ra bị coi là chưa tới hạn dùng | Các ca có tua giờ (T27, T28, T29) chỉ kiểm mã trả về của `verify-email`, không gọi `me` |
| 10 | Lệnh `EVAL` không có trên một số Redis được quản lý (hạn chế script) | Kiểm môi trường triển khai trước khi merge |

## 13. References

- US: `docs/stories/US-IDENTITY-001-dang-ky-tai-khoan.md`
- TDD liên quan: `docs/tdd/TDD-PLATFORM-001-chay-tiep-khi-bo-nho-dem-loi.md` (`RedisGuard`, `IConnectionMultiplexer` dùng chung)
- ADR: ADR-002 (pipeline), ADR-003 (một use case một file), ADR-005 (thời điểm UTC, `TimeProvider`), ADR-006 (cookie HttpOnly, kiểm origin), ADR-008 (`Result` và lỗi song ngữ)
- Database: `docs/database/overview.md`
- Code mẫu: `application/features/identity/Login.cs`, `GoogleLogin.cs`, `SessionIssuer.cs`; `api/endpoints/AuthEndpoints.cs`; `application/common/PostCommitActionQueue.cs`, `TransactionBehavior.cs`; `infrastructure/services/RedisGuard.cs`; test mẫu `tests.integration/api/AuthApiFactory.cs`, `RedisOutageApiTests.cs`

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-21 | kelangthang | Tạo mới |
| 2 | 2027-01-02 | kelangthang | Sửa theo review code TDD-IDENTITY-002 (Q2): mã gửi sát cuối cửa sổ 24 giờ vẫn sống đủ 15 phút. Thêm T36 |
