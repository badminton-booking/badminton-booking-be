---
id: TDD-IDENTITY-002
story: US-IDENTITY-002
status: approved
author: kelangthang
reviewer: kelangthang
version: 3
updated: 2027-01-02
---

# TDD-IDENTITY-002: Quên mật khẩu và đổi mật khẩu

## 1. Context & Goals

### 1.1 Problem

Đã có: đăng ký, xác thực email bằng mã (TDD-IDENTITY-001), đăng nhập mật khẩu và Google, refresh, logout, gửi email, kho mã trên Redis.

Còn thiếu (US-IDENTITY-002): quên mật khẩu, đổi mật khẩu, và thu hồi phiên của mọi thiết bị.

### 1.2 Goals

- 3 API mới: yêu cầu mã đặt lại, đặt lại mật khẩu, đổi mật khẩu.
- Mã đặt lại tách riêng mã xác thực email.
- Đổi hoặc đặt lại mật khẩu thu hồi đúng các phiên, kể cả khi thiết bị khác đang refresh cùng lúc.

### 1.3 Non-goals

- Email báo "mật khẩu vừa được đổi", danh sách thiết bị, đăng xuất từng thiết bị.
- Thu hồi access token ngay lập tức (chậm nhất 15 phút, R20).
- Gỡ liên kết Google, đổi email, sửa hồ sơ, lịch sử mật khẩu, email tiếng Anh.

## 2. Architecture

### 2.1 File tạo mới / sửa

Đường dẫn tính từ `be_rallyhubv2/`, bỏ tiền tố `be_rallyhubv2.`.

| Project | File | Tạo / Sửa | Nội dung |
| --- | --- | --- | --- |
| application | `features/identity/ForgotPassword.cs` | Tạo | `ForgotPasswordCommand` + `ForgotPasswordValidator` + `ForgotPasswordHandler` |
| application | `features/identity/ResetPassword.cs` | Tạo | `ResetPasswordCommand` + `ResetPasswordValidator` + `ResetPasswordHandler` |
| application | `features/identity/ChangePassword.cs` | Tạo | `ChangePasswordCommand` + `ChangePasswordValidator` + `ChangePasswordHandler` |
| application | `features/identity/IdentityDtos.cs` | Sửa | `ForgotPasswordRequest`, `ResetPasswordRequest`, `ChangePasswordRequest` |
| application | `features/identity/IdentityErrors.cs` | Sửa | Mã lỗi mục 8 |
| application | `features/identity/VerificationCodeSender.cs` | Sửa | `SendResetCodeAsync` và mẫu email đặt lại |
| application | `features/identity/RefreshSession.cs` | Sửa | Khóa dòng user trước khi xoay token (mục 9) |
| application | `features/identity/Login.cs`, `GoogleLogin.cs` | Sửa | Khóa và tải lại user (mục 7) |
| application | `common/Ports.cs` | Sửa | `IVerificationCodeStore`: thêm `IssueResetAsync`, `AttemptResetAsync` |
| application | `common/ErrorMessages.resx`, `ErrorMessages.vi.resx` | Sửa | Câu lỗi mục 8 |
| domain | `repositories/IUserRepository.cs` | Sửa | `LockAsync(userId, ct)`, `LockAndReloadAsync(user, ct)` |
| domain | `repositories/IRefreshTokenRepository.cs` | Sửa | `RevokeAllAsync(userId, exceptFamilyId, now, ct)` |
| infrastructure | `persistence/repositories/UserRepository.cs` | Sửa | `SELECT 1 FROM users WHERE id = ... FOR NO KEY UPDATE`. `LockAndReloadAsync` khóa rồi `Entry(user).ReloadAsync` |
| infrastructure | `persistence/repositories/RefreshTokenRepository.cs` | Sửa | `ExecuteUpdateAsync` thu hồi mọi token còn hiệu lực của user |
| infrastructure | `services/RedisVerificationCodeStore.cs` | Sửa | Key `rallyhub:reset:{email}`, script đặt lại |
| api | `endpoints/AuthEndpoints.cs` | Sửa | 3 route |
| tests.unit | `features/identity/ForgotPasswordTests.cs`, `ResetPasswordTests.cs`, `ChangePasswordTests.cs`, `IdentityFakes.cs` | Tạo / Sửa | Test Unit |
| tests.integration | `api/PasswordApiTests.cs` | Tạo | Test API |
| tests.integration | `infrastructure/RedisVerificationCodeStoreTests.cs` | Sửa | Test script đặt lại |

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE[Frontend] -->|HTTP + cookie| RL[Rate limit + Origin]
    RL --> EP[AuthEndpoints]
    EP -->|ISender| PL[Pipeline: Log, Validate, Constraint, Transaction]
    PL --> H[Handler]
    H --> DB[(PostgreSQL)]
    H --> R[(Redis: kho mã)]
    PL -->|sau commit| M[IEmailSender]
```

### 2.3 Ghi chú thiết kế

| # | Quyết định | Lý do |
| --- | --- | --- |
| 1 | Thêm 2 hàm `IssueResetAsync`, `AttemptResetAsync`, không thêm tham số vào hàm cũ | Code xác thực email và test của nó không đổi |
| 2 | `IssueResetAsync` dùng lại script `issue`, chỉ đổi key | Luật 60 giây và 10 lần giống hệt (R6) |
| 3 | Đặt lại mật khẩu có script `attempt` riêng: **so mã trước, xét `used` sau** | Script cũ trả `AlreadyUsed` trước khi so mã, nên mã sai vẫn ra M7, trái R10 |
| 4 | Mã băm như cũ: `HashToken("{email}:{mã}")` | Hai loại mã đã tách bằng key |
| 5 | Mọi luồng đổi mật khẩu hoặc cấp phiên theo mật khẩu đều **khóa dòng user** rồi mới quyết định. User đã đọc trước khi khóa thì phải tải lại (`LockAndReloadAsync`), vì EF trả lại object đang track với giá trị cũ | Chặn các thao tác đồng thời (mục 9) |
| 6 | Đổi mật khẩu giữ lại family của refresh token trong cookie | R18. Cookie `refresh_token` có path `/api/v1/auth` nên API này nhận được |
| 7 | Đặt lại thành công thì endpoint gọi `ClearAuthCookies` | R12: không tự đăng nhập, FE về màn Đăng nhập. Trình duyệt đang đăng nhập tài khoản khác cũng phải đăng nhập lại, chấp nhận |
| 8 | 3 route dùng `RequireRateLimiting(RateLimitPolicies.Auth)` | R22: đếm chung theo IP với login, Google, register, verify-email, resend-verification, cửa sổ 1 phút cố định |
| 9 | Lỗi của đổi mật khẩu không dùng 401 | FE coi 401 là hết phiên |

## 3. Data Model

### 3.1 Entity / bảng

| Entity (bảng) | Thay đổi | Chi tiết |
| --- | --- | --- |
| `User` (`users`) | Không đổi | Ghi `password_hash`, `status`, `email_verified_at` |
| `RefreshToken` (`refresh_tokens`) | Không đổi | Ghi `revoked_at`, `updated_at` |

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc | Database | Hay handler kiểm |
| --- | --- | --- |
| Email duy nhất, chữ thường | `ux_users_email`, `ck_users_email_normalized` | Handler chuẩn hóa trước khi tìm |
| Mật khẩu mới đúng R19 | Không | Validator |
| Không ghi đè mật khẩu hay trạng thái bằng dữ liệu cũ | Không | Đổi: `LockAsync` rồi mới đọc user. Đặt lại, Google login: `LockAndReloadAsync` rồi mới kiểm và ghi |
| Phiên cũ không sống lại khi refresh đồng thời | Không | `LockAsync` ở cả đổi, đặt lại và refresh |
| Không cấp phiên bằng mật khẩu vừa bị thay | Không | `LoginHandler`: `LockAndReloadAsync`, so lại hash |
| Một mã chỉ dùng 1 lần | Không (Redis) | Script `attempt` chạy nguyên khối |

### 3.3 Migration

- Có migration: **Không**.

### 3.4 Dữ liệu trong Redis

Key `rallyhub:reset:{email}`, kiểu hash, các trường và TTL 24 giờ giống `rallyhub:verify:{email}`, gồm cả việc gia hạn khi key còn sống dưới 15 phút (TDD-IDENTITY-001 mục 3.4, T36).

Script `attempt` của mã đặt lại (tham số: `now`, `hash`, tối đa 5, hạn 900000 ms):

1. Key không tồn tại: trả `NoCode`.
2. `hash` khác: `attempts += 1`, nếu `attempts >= 5` thì `state = cancelled`, trả `Wrong`.
3. `state = used`: trả `AlreadyUsed`.
4. `state = cancelled` hoặc `now - sentAt > 15 phút`: trả `Expired`.
5. `state = used`, trả `Verified`.

## 4. State Diagram

Mã đặt lại:

```mermaid
stateDiagram-v2
    [*] --> active: Yêu cầu mã
    active --> used: Đặt lại thành công
    active --> cancelled: Sai lần thứ 5
    active --> expired: Quá 15 phút
    active --> active: Yêu cầu mã mới
    used --> active: Yêu cầu mã mới
    cancelled --> active: Yêu cầu mã mới
    expired --> active: Yêu cầu mã mới
```

`expired` không lưu trong Redis, tính từ `sentAt`. Mã `used` hoặc hết hạn bị nhập sai đủ 5 lần cũng thành `cancelled`, người dùng vẫn thấy `ResetCodeExpired`. Tài khoản `NotVerified` chuyển sang `Verified` khi đặt lại thành công (R11).

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | `ForgotPasswordValidator`, handler | Kiểm định dạng, `Trim().ToLowerInvariant()` | `Identity.EmailRequired`, `Identity.EmailInvalid` |
| R2 | `ForgotPasswordHandler` | Không chặn theo trạng thái xác thực hay `PasswordHash` | |
| R3 | `ForgotPasswordHandler` | Không có user, hoặc `Banned`, thì dừng trước khi cấp mã | `Identity.EmailNotRegistered`, `Identity.AccountBanned` |
| R4 | `ResetPasswordValidator`, script | 6 chữ số, hạn 900000 ms | `Identity.VerificationCodeInvalid`, `Identity.ResetCodeExpired` |
| R5 | Script `issue` | Ghi đè `hash`, `attempts = 0` | `Identity.ResetCodeInvalid` |
| R6 | Script `issue` | 60 giây, 10 lần trong 24 giờ | `Identity.CodeRequestTooMany` |
| R7 | `RedisVerificationCodeStore` | Key `reset:` khác key `verify:` | `Identity.ResetCodeInvalid` |
| R8 | `VerificationCodeSender.SendResetCodeAsync` | Mẫu tiếng Việt, gửi sau commit. `PostCommitActionQueue` chỉ log khi gửi lỗi | |
| R9 | `ResetPasswordHandler`, script | Không có user hoặc sai mã | `Identity.ResetCodeInvalid` |
| R10 | Script `attempt` đặt lại, handler | So mã trước. `Expired`, `NoCode`, `AlreadyUsed` cùng 1 lỗi | `Identity.ResetCodeExpired` |
| R11 | `ResetPasswordHandler` | `NotVerified` thì đặt `Verified`, `EmailVerifiedAt = TimeProvider` | |
| R12 | `ResetPasswordHandler`, endpoint | `RevokeAllAsync(userId, null)`, xóa cookie, không cấp phiên | |
| R13 | `ResetPasswordHandler` | Không so với mật khẩu cũ | |
| R14 | `ResetPasswordHandler` | Khóa và tải lại user, kiểm `Banned` trước khi xét mã | `Identity.AccountBanned` |
| R15 | Endpoint, validator, `ChangePasswordHandler` | Thứ tự ở mục 6.2 | `Auth.Unauthorized`, `Identity.CurrentPasswordWrong` |
| R16 | `ChangePasswordHandler` | `PasswordHash is null` | `Identity.PasswordNotSet` |
| R17 | `ChangePasswordHandler` | So `NewPassword` với `CurrentPassword` sau khi mật khẩu hiện tại đã đúng | `Identity.PasswordUnchanged` |
| R18 | `ChangePasswordHandler` | `RevokeAllAsync(userId, familyHiệnTại)` | |
| R19 | 2 validator | Như `RegisterValidator`, để trống cũng là `PasswordWeak` | `Identity.PasswordWeak` |
| R20 | `JwtTokenService` (có sẵn) | Access token sống 15 phút, refresh đã bị thu hồi | |
| R21 | `ForgotPasswordHandler`, `ResetPasswordHandler` | `EnsureAvailableAsync` là bước đầu tiên của handler. Đổi mật khẩu không gọi Redis | `Common.Unexpected` |
| R22 | Route | `RateLimitPolicies.Auth` | `Common.RateLimited` |

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/auth/forgot-password` | Công khai (người quên mật khẩu chưa đăng nhập được) | Gửi mã đặt lại | AC-01, 03, 04, 05, 07, 08, 23 |
| POST | `/api/v1/auth/reset-password` | Công khai (bảo vệ bằng mã trong email) | Đặt mật khẩu mới | AC-02, 04, 06, 09–17, 23 |
| POST | `/api/v1/auth/change-password` | `.RequireAuthorization()` | Đổi mật khẩu khi đang đăng nhập | AC-16, 18–24 |

Quy ước chung: thành công trả **204**. Lỗi là `ProblemDetails` có `code`, `traceId`, lỗi validate thêm `errors[]`. Request ghi có `Origin` (hoặc `Referer`) thì phải thuộc `Cors:AllowedOrigins` hoặc cùng host. Không có cả hai thì chỉ qua khi không mang cookie đăng nhập. Sai: 403 `Common.OriginNotAllowed`. Cả 3 API chịu giới hạn tần suất (429 `Common.RateLimited`).

### 6.2 Chi tiết từng API

#### POST /api/v1/auth/forgot-password

**Mục đích:** gửi mã 6 chữ số để đặt lại mật khẩu. Nút "Gửi lại mã" cũng gọi API này. **AC:** AC-01, 03, 04, 05, 07, 08, 23. **Quy tắc:** R1–R8, R21, R22.

**Quyền:** công khai.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| body | `email` | string | Có | Tối đa 320 ký tự sau khi trim |

```json
{ "email": "an@gmail.com" }
```

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `email` | Không trống | `Identity.EmailRequired` |
| `email` | Đúng định dạng, `Trim().Length <= 320` | `Identity.EmailInvalid` |

**Xử lý** (`ForgotPasswordCommand(Email) : ICommand, ISensitiveRequest`)

1. `store.EnsureAvailableAsync`. Redis lỗi → 500.
2. `email = Trim().ToLowerInvariant()`, `users.GetByEmailAsync`.
3. Không có user → `Identity.EmailNotRegistered`.
4. `Banned` → `Identity.AccountBanned`.
5. `codeSender.SendResetCodeAsync(email)`: sinh mã, `IssueResetAsync`. `Denied` → `Identity.CodeRequestTooMany`.
6. `Issued`: xếp việc gửi email vào hàng đợi sau commit, trả thành công. Không ghi gì vào PostgreSQL.

**Response 204**: không body.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Identity.CodeRequestTooMany` | Chưa đủ 60 giây hoặc đã đủ 10 lần |
| 403 | `Identity.AccountBanned` | Tài khoản bị khóa |
| 404 | `Identity.EmailNotRegistered` | Chưa có tài khoản |
| 422 | `Validation.Failed` | Sai validation |
| 429 | `Common.RateLimited` | Quá 5 lần/phút |
| 500 | `Common.Unexpected` | Redis không truy cập được |

Ví dụ lỗi:

```json
{
  "title": "Not Found",
  "status": 404,
  "detail": "Email chưa được đăng ký.",
  "code": "Identity.EmailNotRegistered",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as ForgotPasswordHandler
    participant S as VerificationCodeSender
    participant R as Redis
    participant DB as PostgreSQL
    participant M as IEmailSender
    C->>E: POST /api/v1/auth/forgot-password {email}
    Note over E: Rate limit (429), Origin (403)
    E->>P: Send(ForgotPasswordCommand)
    P->>P: Validate (sai: 422), BEGIN
    P->>H: Handle
    H->>R: PING
    alt Redis lỗi
        H-->>C: 500 Common.Unexpected
    end
    H->>DB: SELECT users WHERE email = ...
    alt không có user
        H-->>C: 404 Identity.EmailNotRegistered
    else Banned
        H-->>C: 403 Identity.AccountBanned
    else
        H->>S: SendResetCodeAsync(email)
        S->>R: script issue trên reset:{email}
        alt Denied
            H-->>C: 400 Identity.CodeRequestTooMany
        else Issued
            S->>S: Enqueue gửi email
            P->>DB: COMMIT
            P->>M: Gửi email chứa mã (lỗi chỉ log)
            E-->>C: 204
        end
    end
```

#### POST /api/v1/auth/reset-password

**Mục đích:** đặt mật khẩu mới bằng mã trong email, đăng xuất mọi thiết bị. **AC:** AC-02, 04, 06, 09–17, 23. **Quy tắc:** R4, R5, R7, R9–R14, R19–R22.

**Quyền:** công khai.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| body | `email` | string | Có | |
| body | `code` | string | Có | Đúng 6 chữ số |
| body | `newPassword` | string | Có | Theo R19 |

```json
{ "email": "an@gmail.com", "code": "731204", "newPassword": "caulong456" }
```

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `email` | Không trống | `Identity.EmailRequired` |
| `email` | Đúng định dạng, `Trim().Length <= 320` | `Identity.EmailInvalid` |
| `code` | Không trống, khớp `^[0-9]{6}$` | `Identity.VerificationCodeInvalid` |
| `newPassword` | Không trống, 8–128 ký tự, có chữ cái không dấu và chữ số | `Identity.PasswordWeak` |

Validation chạy trước handler, nên mật khẩu yếu không bị tính là 1 lần sai mã (R19).

**Xử lý** (`ResetPasswordCommand(Email, Code, NewPassword) : ICommand, ISensitiveRequest`)

1. `store.EnsureAvailableAsync`. Redis lỗi → 500.
2. Chuẩn hóa email, `users.GetByEmailAsync`.
3. Không có user → `Identity.ResetCodeInvalid`.
4. `users.LockAndReloadAsync(user)`: khóa dòng user và tải lại giá trị mới nhất.
5. `Banned` → `Identity.AccountBanned`, không xét mã.
6. `AttemptResetAsync(email, HashToken("{email}:{code}"))`:

| Kết quả | Trả về |
| --- | --- |
| `Wrong` | `Identity.ResetCodeInvalid` |
| `Expired`, `NoCode`, `AlreadyUsed` | `Identity.ResetCodeExpired` |
| `Verified` | đi tiếp |

7. `user.PasswordHash = Hash(NewPassword)`. Nếu `NotVerified`: `Status = Verified`, `EmailVerifiedAt = now`.
8. `refreshTokens.RevokeAllAsync(user.Id, null, now)`.
9. Transaction behavior lưu và commit. Endpoint gọi `ClearAuthCookies`, trả 204.

**Response 204**: không body, kèm `Set-Cookie` xóa `access_token` và `refresh_token`.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Identity.ResetCodeInvalid` | Sai mã, hoặc email chưa có tài khoản |
| 400 | `Identity.ResetCodeExpired` | Mã đúng nhưng hết hạn, bị hủy, đã dùng, hoặc không còn mã để so |
| 403 | `Identity.AccountBanned` | Tài khoản bị khóa |
| 422 | `Validation.Failed` | Sai validation |
| 429 | `Common.RateLimited` | Quá 5 lần/phút |
| 500 | `Common.Unexpected` | Redis không truy cập được |

Ví dụ lỗi:

```json
{
  "title": "Bad Request",
  "status": 400,
  "detail": "Email hoặc mã đặt lại mật khẩu không đúng.",
  "code": "Identity.ResetCodeInvalid",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as ResetPasswordHandler
    participant R as Redis
    participant DB as PostgreSQL
    C->>E: POST /api/v1/auth/reset-password {email, code, newPassword}
    Note over E: Rate limit (429), Origin (403)
    E->>P: Send(ResetPasswordCommand)
    P->>P: Validate (sai: 422), BEGIN
    P->>H: Handle
    H->>R: PING
    alt Redis lỗi
        H-->>C: 500 Common.Unexpected
    end
    H->>DB: SELECT users WHERE email = ...
    alt không có user
        H-->>C: 400 Identity.ResetCodeInvalid
    end
    H->>DB: SELECT users ... FOR NO KEY UPDATE
    H->>DB: Tải lại user
    alt Banned
        H-->>C: 403 Identity.AccountBanned
    end
    H->>R: script attempt trên reset:{email}
    alt Wrong
        H-->>C: 400 Identity.ResetCodeInvalid
    else Expired, NoCode, AlreadyUsed
        H-->>C: 400 Identity.ResetCodeExpired
    else Verified
        H->>H: Gán PasswordHash, Verified nếu cần
        H->>DB: UPDATE refresh_tokens SET revoked_at WHERE user_id AND revoked_at IS NULL
        P->>DB: SaveChanges + COMMIT
        E-->>C: 204 + xóa cookie
    end
```

#### POST /api/v1/auth/change-password

**Mục đích:** đổi mật khẩu, giữ thiết bị đang dùng, đăng xuất thiết bị khác. **AC:** AC-16, 18–24. **Quy tắc:** R15–R20, R22.

**Quyền:** `.RequireAuthorization()`.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| cookie | `access_token` | string | Có | Xác định người dùng |
| cookie | `refresh_token` | string | Không | Xác định phiên được giữ lại |
| body | `currentPassword` | string | Có | |
| body | `newPassword` | string | Có | Theo R19 |

```json
{ "currentPassword": "caulong123", "newPassword": "caulong456" }
```

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `currentPassword` | Không trống | `Identity.PasswordRequired` |
| `currentPassword` | Tối đa 128 ký tự (dài hơn thì chắc chắn sai) | `Identity.CurrentPasswordWrong` |
| `newPassword` | Không trống, 8–128 ký tự, có chữ cái không dấu và chữ số | `Identity.PasswordWeak` |

**Xử lý** (`ChangePasswordCommand(CurrentPassword, NewPassword, RefreshToken?) : ICommand, ISensitiveRequest`)

1. `userId = currentUser.UserId`.
2. `users.LockAsync(userId)`, **rồi mới** `users.GetByIdAsync(userId)`. Không có user → `Auth.Unauthorized`.
3. `Banned` → `Identity.AccountBanned`.
4. `PasswordHash is null` → `Identity.PasswordNotSet`.
5. `!Verify(CurrentPassword, PasswordHash)` → `Identity.CurrentPasswordWrong`.
6. `NewPassword == CurrentPassword` → `Identity.PasswordUnchanged`.
7. `PasswordHash = Hash(NewPassword)`.
8. Có `RefreshToken` thì `GetByHashAsync`. Token thuộc đúng `userId` thì giữ `FamilyId` của nó, ngược lại không giữ gì.
9. `refreshTokens.RevokeAllAsync(userId, familyGiữLại, now)`, chỉ đụng token còn `revoked_at IS NULL`. Không có family giữ lại thì thu hồi tất cả. Commit.

**Response 204**: không body, không đổi cookie.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Identity.CurrentPasswordWrong` | Sai mật khẩu hiện tại |
| 400 | `Identity.PasswordUnchanged` | Mật khẩu mới trùng mật khẩu hiện tại |
| 401 | `Auth.Unauthorized` | Chưa đăng nhập |
| 403 | `Identity.AccountBanned` | Tài khoản bị khóa |
| 409 | `Identity.PasswordNotSet` | Tài khoản chỉ đăng nhập bằng Google |
| 422 | `Validation.Failed` | Sai validation |
| 429 | `Common.RateLimited` | Quá 5 lần/phút |

Ví dụ lỗi:

```json
{
  "title": "Bad Request",
  "status": 400,
  "detail": "Mật khẩu hiện tại không đúng.",
  "code": "Identity.CurrentPasswordWrong",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as AuthEndpoints
    participant P as Pipeline
    participant H as ChangePasswordHandler
    participant DB as PostgreSQL
    C->>E: POST /api/v1/auth/change-password {currentPassword, newPassword}
    Note over E: Rate limit (429), Origin (403), đăng nhập (401)
    E->>P: Send(ChangePasswordCommand + cookie refresh_token)
    P->>P: Validate (sai: 422), BEGIN
    P->>H: Handle
    H->>DB: SELECT users ... FOR NO KEY UPDATE
    H->>DB: SELECT user theo id
    alt không có user
        H-->>C: 401 Auth.Unauthorized
    else Banned
        H-->>C: 403 Identity.AccountBanned
    else PasswordHash null
        H-->>C: 409 Identity.PasswordNotSet
    else sai mật khẩu hiện tại
        H-->>C: 400 Identity.CurrentPasswordWrong
    else mật khẩu mới trùng
        H-->>C: 400 Identity.PasswordUnchanged
    else hợp lệ
        H->>H: PasswordHash = Hash(newPassword)
        H->>DB: SELECT refresh_tokens theo hash của cookie
        H->>DB: UPDATE refresh_tokens SET revoked_at WHERE user_id AND revoked_at IS NULL AND family_id khác family đang dùng
        P->>DB: SaveChanges + COMMIT
        E-->>C: 204
    end
```

## 7. Activity Diagram

Thay đổi ở `POST /api/v1/auth/refresh` (hợp đồng API không đổi): thêm bước khóa.

```mermaid
flowchart TD
    A[Đọc refresh token theo hash] --> B{Không có hoặc hết hạn?}
    B -- Có --> X[401]
    B -- Không --> C{Đã bị thu hồi?}
    C -- Có --> D[Thu hồi cả family, 401]
    C -- Không --> L[MỚI: LockAsync userId]
    L --> E{User còn Verified?}
    E -- Không --> D
    E -- Có --> F{TryRevokeAsync thành công?}
    F -- Không --> X
    F -- Có --> G[Cấp phiên mới, commit]
```

Thay đổi ở `POST /api/v1/auth/login` (hợp đồng API không đổi): khóa và so lại hash trước khi cấp phiên.

```mermaid
sequenceDiagram
    participant H as LoginHandler
    participant DB as PostgreSQL
    H->>DB: SELECT user theo email
    H->>H: So mật khẩu (sai: 401 InvalidCredentials)
    H->>H: Nhớ hash vừa so
    H->>DB: MỚI: SELECT users ... FOR NO KEY UPDATE (chờ nếu đang đổi mật khẩu)
    H->>DB: MỚI: tải lại user
    alt hash khác hash đã so
        H-->>H: 401 Identity.InvalidCredentials
    else
        H->>H: Kiểm Banned, NotVerified như cũ
        H->>DB: INSERT refresh_tokens, COMMIT
    end
```

Thay đổi ở `POST /api/v1/auth/google`: chỉ ở nhánh liên kết tài khoản có sẵn theo email. Gọi `LockAndReloadAsync(existing)` **trước** khi kiểm `NotVerified`. Nếu đặt lại mật khẩu vừa commit thì tài khoản đã là `Verified`, nên mật khẩu mới không bị xóa.

## 8. Error Codes

| Code | HTTP | Tiếng Việt | Tiếng Anh | US | API |
| --- | --- | --- | --- | --- | --- |
| `Identity.ResetCodeInvalid` | 400 | Email hoặc mã đặt lại mật khẩu không đúng. | The email or password reset code is incorrect. | M6 | reset |
| `Identity.ResetCodeExpired` | 400 | Mã đặt lại mật khẩu không còn hiệu lực. Vui lòng yêu cầu mã mới. | The password reset code is no longer valid. Please request a new one. | M7 | reset |
| `Identity.CurrentPasswordWrong` | 400 | Mật khẩu hiện tại không đúng. | Your current password is incorrect. | M10 | change |
| `Identity.PasswordNotSet` | 409 | Tài khoản chưa có mật khẩu. Vui lòng dùng Quên mật khẩu để đặt mật khẩu. | This account has no password yet. Use Forgot password to set one. | M11 | change |
| `Identity.PasswordUnchanged` | 400 | Mật khẩu mới phải khác mật khẩu hiện tại. | The new password must differ from your current password. | M12 | change |

Mã dùng lại: `EmailRequired` (M1), `EmailInvalid` (M2), `EmailNotRegistered` (M3), `CodeRequestTooMany` (M4), `PasswordWeak` (M5), `AccountBanned` (M8), `Auth.Unauthorized` (M9), `VerificationCodeInvalid` (M13), `Common.Unexpected` (M14), `PasswordRequired` (M15), `Common.RateLimited` (M16).

## 9. Concurrency & Transaction

Đổi mật khẩu, đặt lại mật khẩu, refresh, login và Google login (nhánh liên kết) đều khóa **dòng user trước**, rồi mới ghi hoặc chèn `refresh_tokens`. Cùng thứ tự khóa nên không deadlock.

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| 2 request yêu cầu mã cùng lúc | Script `issue` nguyên khối | 1 lần 204, lần kia M4 |
| Bấm Đặt lại 2 lần | Script `attempt` nguyên khối | 1 lần 204, lần kia M7 |
| 2 thiết bị cùng đổi mật khẩu, hoặc bấm Đổi 2 lần | Khóa user, đọc user sau khi khóa | 1 lần 204, lần kia M10 |
| Thiết bị khác refresh đúng lúc đổi hoặc đặt lại | Khóa user ở cả hai phía | Thiết bị đó bị đăng xuất (R20) |
| Login bằng mật khẩu cũ đúng lúc đổi hoặc đặt lại | Login khóa user rồi so lại hash | 401 `InvalidCredentials`, hoặc phiên vừa cấp bị thu hồi |
| Google login liên kết tài khoản `NotVerified` đúng lúc đặt lại | Khóa và tải lại user trước khi kiểm `NotVerified` | Mật khẩu mới được giữ |
| Verify-email đúng lúc đặt lại | Không chặn thêm: phải có mã xác thực trong hộp thư của chủ email | Chấp nhận |
| Logout đúng lúc refresh cùng phiên | Không chặn thêm, lỗi có sẵn (mục 12) | Ngoài phạm vi |

Vì sao refresh phải khóa: không khóa thì token mới do refresh chèn (chưa commit) không nằm trong câu `UPDATE` thu hồi, nên sống tiếp.

```mermaid
sequenceDiagram
    participant A as Đổi mật khẩu
    participant DB as PostgreSQL
    participant B as Refresh (thiết bị khác)
    alt Refresh khóa trước
        B->>DB: Khóa user, thu hồi token cũ, chèn token mới
        A->>DB: Khóa user (chờ)
        B->>DB: COMMIT
        A->>DB: UPDATE thu hồi (thấy cả token mới), COMMIT
    else Đổi mật khẩu khóa trước
        A->>DB: Khóa user, UPDATE thu hồi
        B->>DB: Khóa user (chờ)
        A->>DB: COMMIT
        B->>DB: TryRevoke token cũ: 0 dòng, trả 401
    end
```

## 10. Test Plan

Mỗi test gắn `[Trait("Spec", "TDD-IDENTITY-002/Txx")]`.

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-03, R1 | Unit | Validator forgot | email trống, `an@`, 321 ký tự | `EmailRequired`, `EmailInvalid`, `EmailInvalid` |
| T02 | AC-03, R3 | Unit | Không có user, hoặc user `Banned` | Handle forgot | `EmailNotRegistered`, `AccountBanned`, không cấp mã |
| T03 | R2, R8 | Unit | User `NotVerified`, `Verified`, chỉ Google | Handle forgot | Thành công, email xếp hàng đợi |
| T04 | R6, `CodeRequestTooMany` | Unit | Store trả `Denied` | Handle forgot | `CodeRequestTooMany`, không xếp email |
| T05 | AC-11, AC-17, R4, R19 | Unit | Validator reset | email trống, `an@`. code trống, `12a456`, `12345`. Mật khẩu trống, `cau1`, `12345678`, `abcdefgh`, 129 ký tự | `EmailRequired`, `EmailInvalid`, `VerificationCodeInvalid`, `PasswordWeak` |
| T06 | R10, `ResetCodeInvalid`, `ResetCodeExpired` | Unit | Store trả `Wrong`, `Expired`, `NoCode`, `AlreadyUsed` | Handle reset | `ResetCodeInvalid` cho `Wrong`, còn lại `ResetCodeExpired`. Mật khẩu không đổi, không thu hồi |
| T07 | R9, R14 | Unit | Không có user, hoặc `Banned` | Handle reset | `ResetCodeInvalid`, `AccountBanned`. Không gọi `AttemptResetAsync` |
| T08 | R11, R12, R13 | Unit | User `NotVerified`, store trả `Verified` | Handle reset | Hash mới, `Verified`, `EmailVerifiedAt`, gọi `LockAndReloadAsync` trước khi kiểm `Banned`, rồi `RevokeAllAsync(userId, null)` |
| T09 | AC-19, R15, R19 | Unit | Validator change | current trống, new `cau1` | `PasswordRequired`, `PasswordWeak` |
| T10 | AC-16, 20, 21, R15–R17 | Unit | `Banned` kèm sai mật khẩu, hash null, sai current, new trùng current, sai current kèm new trùng | Handle change | `AccountBanned`, `PasswordNotSet`, `CurrentPasswordWrong`, `PasswordUnchanged`, `CurrentPasswordWrong` |
| T11 | R18 | Unit | Cookie là token của mình, của người khác, hoặc không có | Handle change | Giữ đúng family của mình, 2 ca sau thu hồi tất cả |
| T12 | R10 | Integration (Redis) | Mã đặt lại đã dùng | Attempt mã sai, rồi mã đúng | `Wrong`, `AlreadyUsed` |
| T13 | AC-07, R7 | Integration (Redis) | Đã gửi mã xác thực 10 lần | `IssueResetAsync`, thử mã xác thực trên key reset | `Issued`, `Wrong` |
| T14 | AC-05, R6 | Integration (Redis) | Đồng hồ giả | Gửi 10 lần cách 60 giây, lần 11, rồi sau 24 giờ | `Issued` x10, `Denied`, `Issued` |
| T15 | R5 | Integration (Redis) | Mã A đã sai 4 lần | Cấp mã B, thử A rồi B | `Wrong`, `Verified` |
| T16 | AC-01, R1, R4, R8 | Integration | User `an@gmail.com` | forgot `" An@Gmail.com "` | 204, email tới `an@gmail.com`, có mã 6 số, "15 phút", câu dặn bỏ qua |
| T17 | AC-02, R9, R12 | Integration | Có mã | reset `caulong456` | 204, cookie bị xóa. Login mật khẩu mới 200, cũ 401 |
| T18 | AC-03, R3 | Integration | | forgot email sai, chưa có, bị khóa | 422, 404 `EmailNotRegistered`, 403 `AccountBanned`, không email |
| T19 | AC-04, R5, R6 | Integration | Đồng hồ giả | forgot, sau 30 giây, sau 61 giây. reset mã cũ rồi mã mới | 204, 400 `CodeRequestTooMany`, 204. `ResetCodeInvalid`, 204 |
| T20 | AC-06, R7 | Integration | `NotVerified` có cả 2 mã | reset bằng mã xác thực, rồi verify-email | 400 `ResetCodeInvalid`, verify 200 |
| T21 | AC-08, R8 | Integration | Email sender ném lỗi | forgot, sau 30 giây, hết lỗi và sau 60 giây | 204, 400, 204 có email |
| T22 | AC-09, R9 | Integration | Đồng hồ giả, có mã | Sai 5 lần, nhập đúng, sau 60 giây xin mã mới rồi reset bằng mã đó | `ResetCodeInvalid` x5, `ResetCodeExpired`, forgot 204, reset 204 |
| T23 | AC-10, R4, R10 | Integration | Đồng hồ giả, mã đã 16 phút | reset sai mã, đúng mã | `ResetCodeInvalid`, `ResetCodeExpired`, mật khẩu cũ vẫn login |
| T24 | AC-12, R2, R11 | Integration | Đăng ký `binh1234`, chưa xác thực | reset `caulong456`, resend-verification | Login mới 200, `binh1234` 401, resend 409 `EmailAlreadyVerified` |
| T25 | AC-13, R2 | Integration | User chỉ Google | reset `caulong789` | Login mật khẩu 200, login Google 200 |
| T26 | AC-14, R12, R20 | Integration | 2 client đã đăng nhập | reset | Cả 2 client refresh trả 401 |
| T27 | AC-15, R13 | Integration | Mật khẩu `caulong123` | reset thành `caulong123` | 204 |
| T28 | AC-16, R14, R15 | Integration | Có mã, có phiên, rồi bị khóa | reset đúng mã, change-password | 403 `AccountBanned` cả 2 |
| T29 | AC-17, R19 | Integration | Có mã | 5 mật khẩu sai luật, rồi `caulong1` cùng mã | 422 x5, 204 |
| T30 | AC-18 | Integration | Đã đăng nhập | change sang `caulong456` | 204, login mới 200, cũ 401 |
| T31 | AC-19, R15, `CurrentPasswordWrong` | Integration | | Chưa đăng nhập, thiếu current, sai current, new `cau1` | 401, 422, 400, 422. Mật khẩu không đổi |
| T32 | AC-20, R16, `PasswordNotSet` | Integration | User Google đã đăng nhập | change | 409 `PasswordNotSet` |
| T33 | AC-21, R17, `PasswordUnchanged` | Integration | Đã đăng nhập | new trùng current, current sai kèm new trùng | 400 `PasswordUnchanged`, 400 `CurrentPasswordWrong` |
| T34 | AC-22, R18, R20 | Integration | Client A và B đã đăng nhập | A đổi mật khẩu, cả 2 refresh | A 200, B 401 |
| T35 | AC-23, R21 | Integration | Redis tắt | forgot (email có và không), reset, change | 500, 500, 500, 204. Không email nào được gửi |
| T36 | AC-24, R22 | Integration | Factory mới đặt `AuthPerMinute = 5` (`RateLimitedRegisterApiFactory` là `sealed` và đặt 3), mỗi API một instance. Với change-password, access token tạo thẳng từ `ITokenService` vì login cũng tính lượt, và request có `Origin` vì mang cookie | Gọi 6 lần trong 1 phút (change-password: sai mật khẩu hiện tại) | 5 lần đầu trả lỗi nghiệp vụ, lần 6 429 `Common.RateLimited` |
| T37 | Đồng thời | Integration | Đã đăng nhập, test giữ `FOR NO KEY UPDATE` trên dòng user | Gửi 2 change-password khác mật khẩu mới, kiểm cả hai đang chờ, rồi nhả khóa | 1 lần 204, 1 lần `CurrentPasswordWrong`. Login được bằng mật khẩu của lần 204 |
| T38 | Đồng thời | Integration | Có mã | 2 reset song song, khác mật khẩu mới | 1 lần 204, 1 lần `ResetCodeExpired`. Login được bằng mật khẩu của lần 204 |
| T39 | Đồng thời | Integration | | 2 forgot song song | 1 lần 204, 1 lần `CodeRequestTooMany` |
| T40 | R20, đồng thời | Integration | Test mở transaction, giữ `FOR NO KEY UPDATE` trên dòng user | Gửi refresh. **Chờ 1 giây, kiểm request chưa xong**. Rồi mới thu hồi token và commit | Request chưa xong khi chưa commit, sau đó trả 401 |
| T41 | R12, R18, R20, đồng thời | Integration | Test mở transaction, khóa user, chèn 1 refresh token mới (giả refresh đang chạy), chưa commit | Gửi change-password, kiểm đang chờ, rồi commit. Làm lại với reset-password | 204, token vừa chèn có `revoked_at` |
| T42 | R12, R18, đồng thời | Integration | Test mở transaction, khóa user, đổi `password_hash`, chưa commit | Gửi login bằng mật khẩu cũ, kiểm đang chờ, rồi commit | 401 `InvalidCredentials`, không có refresh token mới |
| T43 | R11, đồng thời | Integration | User `NotVerified`. Test mở transaction, khóa user, đặt `Verified` và hash mới, chưa commit | Gửi Google login cùng email, kiểm đang chờ, rồi commit | 200, `password_hash` vẫn là hash mới |

## 11. External API

Không áp dụng API mới. Gửi email dùng `IEmailSender` (SMTP) có sẵn. Gửi lỗi chỉ ghi log (R8).

## 12. Rủi ro & câu hỏi

| # | Nội dung | Trạng thái |
| --- | --- | --- |
| 1 | Login bằng mật khẩu cũ chạy đúng lúc đổi hoặc đặt lại mật khẩu | Đã chặn (mục 7, 9, T42). Leader chốt 2026-12-24 |
| 2 | Mã đã đánh dấu `used` nhưng commit PostgreSQL lỗi: người dùng phải xin mã mới | Chấp nhận, giống verify-email |
| 3 | Thiết bị bị đăng xuất vẫn dùng được tới khi access token hết hạn (15 phút) | Chấp nhận theo R20 |
| 4 | Route `resend-verification` hiện bind `VerifyEmailRequest` thay vì `ResendVerificationRequest` (lỗi của TDD-IDENTITY-001) | Ngoài phạm vi, sửa riêng |
| 5 | `RefreshSessionHandler` dùng `GetByIdAsync`, không nạp `Profile` và `UserRoles`, nên refresh trả `roles`, `permissions` rỗng và access token mới không có role (lỗi có sẵn) | Ngoài phạm vi, sửa riêng |
| 6 | Logout chạy đúng lúc refresh cùng phiên có thể để sót token mới (lỗi có sẵn) | Ngoài phạm vi |

## 13. References

- US: `docs/stories/US-IDENTITY-002-quen-va-doi-mat-khau.md`
- TDD liên quan: `docs/tdd/TDD-IDENTITY-001-dang-ky-tai-khoan.md`
- ADR: ADR-006 (cookie), ADR-007 (khóa dòng), ADR-008 (lỗi song ngữ)
- Database: `docs/database/overview.md`
- Code mẫu: `features/identity/ResendVerification.cs`, `VerifyEmail.cs`, `RefreshSession.cs`

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-23 | kelangthang | Tạo mới |
| 2 | 2026-12-24 | kelangthang | Sửa theo review vòng 1: khóa và tải lại user ở đặt lại, login, Google login. Thêm T40–T43. Sửa các lỗi nhỏ |
| 3 | 2027-01-02 | kelangthang | Sửa theo review code (Q2): mã gửi sát cuối cửa sổ 24 giờ vẫn sống đủ 15 phút |
