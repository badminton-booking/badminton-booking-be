---
id: TDD-IDENTITY-003
story: US-IDENTITY-003
status: approved
author: nhattam3101
reviewer: kelangthang
version: 3
updated: 2027-01-02
---

# TDD-IDENTITY-003: Tải ảnh giấy tờ để xin làm chủ sân

## 1. Context & Goals

### 1.1 Problem

Đã có: đăng nhập, phân quyền theo permission (`owner_request.create` đã cấp cho vai trò khách hàng), bảng `owner_requests`, và `IFileStorage` tải ảnh lên Cloudinary.

Còn thiếu (US-IDENTITY-003):

- API tải ảnh giấy tờ, và chỗ lưu ảnh nào của ai, loại gì, đã dùng chưa.
- `CloudinaryFileStorage` đang tải ảnh **công khai**, và chỉ kiểm đuôi tệp với content type, chưa kiểm nội dung thật.
- Giới hạn 20 ảnh mỗi người trong 24 giờ.

### 1.2 Goals

- 1 API mới: tải 1 ảnh giấy tờ, trả về mã ảnh.
- Ảnh lưu riêng tư, response không có đường link.
- Đếm đúng 20 ảnh trong 24 giờ, kể cả khi 2 thiết bị cùng tải một lúc.

### 1.3 Non-goals

- Tạo link xem ảnh có hạn 5 phút (US-IDENTITY-005, US-IDENTITY-007).
- Gửi đơn, gắn ảnh vào đơn (US-IDENTITY-004).
- Xóa ảnh, dọn ảnh thừa, đọc chữ trên giấy tờ, nhận HEIC hoặc PDF.
- Ảnh đại diện, ảnh cơ sở, ảnh logo chủ sân.

## 2. Architecture

### 2.1 File tạo mới / sửa

Đường dẫn tính từ `be_rallyhubv2/`, bỏ tiền tố `be_rallyhubv2.`.

| Project | File | Tạo / Sửa | Nội dung |
| --- | --- | --- | --- |
| domain | `entities/OwnerRequestDocument.cs` | Tạo | Entity ảnh giấy tờ (mục 3.1) |
| domain | `enums/OwnerDocumentType.cs` | Tạo | `IdentityFront`, `IdentityBack`, `BusinessLicense` |
| domain | `repositories/IOwnerRequestDocumentRepository.cs` | Tạo | `GetLatestQuotaAsync(userId, ct)` trả `UploadQuota(StartedAt, Used)?` |
| application | `features/identity/UploadOwnerDocument.cs` | Tạo | `UploadOwnerDocumentCommand` + `UploadOwnerDocumentValidator` + `UploadOwnerDocumentHandler` |
| application | `features/identity/IdentityDtos.cs` | Sửa | `UploadOwnerDocumentResponse(Guid DocumentId)` |
| application | `features/identity/IdentityErrors.cs` | Sửa | Mã lỗi mục 8 |
| application | `common/Ports.cs` | Sửa | `IFileStorage`: thêm `UploadPrivateAsync`, `DeletePrivateAsync` |
| application | `common/ErrorMessages.resx`, `ErrorMessages.vi.resx` | Sửa | Câu lỗi mục 8 |
| infrastructure | `services/CloudinaryFileStorage.cs` | Sửa | 2 hàm riêng tư (mục 11), timeout 30 giây khi tải lên, 5 giây khi xóa |
| infrastructure | `persistence/AppDbContext.cs` | Sửa | `DbSet<OwnerRequestDocument>` |
| infrastructure | `persistence/configurations/OwnerRequestDocumentConfiguration.cs` | Tạo | Bảng, index, khóa ngoại |
| infrastructure | `persistence/repositories/OwnerRequestDocumentRepository.cs` | Tạo | Câu đếm lượt (mục 3.4) |
| infrastructure | `persistence/Migrations/` | Tạo | Migration mục 3.3 |
| api | `endpoints/OwnerRequestEndpoints.cs` | Tạo | 1 route, quyền |
| api | `docs/database/overview.md` | Sửa | Thêm bảng `owner_request_documents` vào cụm Identity |
| tests.unit | `features/identity/UploadOwnerDocumentTests.cs`, `infrastructure/CloudinaryFileStorageTests.cs` | Tạo / Sửa | Test Unit |
| tests.unit | `ErrorMessagesTests` | Kiểm | `IdentityErrors` phải có trong `AllCodes()` |
| tests.integration | `api/OwnerDocumentApiTests.cs` | Tạo | Test API, kèm factory có `FakeFileStorage` |

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE[Frontend] -->|multipart + cookie| OR[Rate limit + Origin + quyền]
    OR --> EP[OwnerRequestEndpoints]
    EP -->|ISender| PL[Pipeline: Log, Validate, Constraint, Transaction]
    PL --> H[Handler]
    H -->|tải riêng tư| C[(Cloudinary)]
    H -->|khóa user, đếm, lưu| DB[(PostgreSQL)]
```

### 2.3 Ghi chú thiết kế

| # | Quyết định | Lý do |
| --- | --- | --- |
| 1 | Bảng mới `owner_request_documents`, không dùng các cột `*_image_url` của `owner_requests` | Ảnh có trước đơn. Phải biết người tải, loại, đã dùng chưa (R7) |
| 2 | Trạng thái suy từ `owner_request_id`: null là chưa dùng, có giá trị là đã gắn với đơn | Không thêm cột trạng thái, nên không có chuyện 2 cột lệch nhau |
| 3 | Mỗi dòng ghi `quota_started_at`: lúc bắt đầu đợt 24 giờ mà ảnh đó thuộc về | R9 đếm theo đợt, không phải cửa sổ trượt. Đếm số dòng cùng đợt là ra số lượt, không cần bảng đếm riêng |
| 4 | Đếm bằng PostgreSQL, không dùng Redis | Số lượt và dòng ảnh cùng commit hoặc cùng hủy (R10, R12). Redis lỗi không làm mất lượt |
| 5 | Kiểm lượt 2 lần: trước khi tải lên, và sau khi khóa | Lần 1 chặn sớm, khỏi tải lên Cloudinary. Lần 2 chặn 2 thiết bị cùng tải (mục 9) |
| 6 | Khóa dòng user (`users.LockAsync`, có ở TDD-IDENTITY-002) **sau** khi tải lên xong | Không giữ khóa trong lúc chờ Cloudinary. Khóa theo từng người, An không làm Bình chờ |
| 7 | Nhận dạng ảnh bằng các byte đầu tệp, không xét tên tệp và content type client gửi | R4. Hai thứ kia client sửa được |
| 8 | Thêm 2 hàm riêng tư vào `IFileStorage`, không sửa hàm cũ | Ảnh cơ sở sau này vẫn cần hàm công khai |
| 9 | Dùng kiểu `authenticated` của Cloudinary, không dùng `private` | `private` chỉ chặn ảnh gốc, bản biến đổi (thu nhỏ, cắt) vẫn có thể mở công khai |
| 10 | Tên ảnh trên Cloudinary do Cloudinary sinh ngẫu nhiên, không chứa tên tệp gốc hay mã user | Tên tệp gốc có thể chứa thông tin cá nhân |
| 11 | Route `.DisableAntiforgery()` | .NET 8 bắt buộc antiforgery token với form. Dự án chống CSRF bằng `OriginValidationMiddleware`, vẫn chạy cho route này |
| 12 | Trường `type` bind là chuỗi, không bind thẳng enum | Bind enum sai thì ASP.NET trả 400 chung, không ra được M6 |
| 13 | Command gắn `ISensitiveRequest` | Không ghi nội dung ảnh giấy tờ vào log |
| 14 | Tạo ảnh thành công trả 200, không phải 201 | `ApiEndpoint.ToResponse<T>` trả 200, và không có URL nào để đưa vào `Location` |

## 3. Data Model

### 3.1 Entity / bảng

| Entity (bảng) | Thay đổi | Chi tiết |
| --- | --- | --- |
| `OwnerRequestDocument` (`owner_request_documents`) | Thêm | Xem bảng cột bên dưới, kế thừa `BaseEntity` |
| `User` (`users`) | Không đổi | Chỉ khóa dòng |
| `OwnerRequest` (`owner_requests`) | Không đổi | Ba cột `*_image_url` để TDD-IDENTITY-004 quyết |

| Cột | Kiểu | Null | Ý nghĩa |
| --- | --- | --- | --- |
| `id` | uuid | Không | Mã ảnh trả cho khách |
| `user_id` | uuid | Không | Người tải |
| `type` | varchar(30) | Không | `IDENTITY_FRONT`, `IDENTITY_BACK`, `BUSINESS_LICENSE` |
| `storage_key` | varchar(500) | Không | `public_id` trên Cloudinary, không trả ra API |
| `quota_started_at` | timestamptz | Không | Lúc bắt đầu đợt 24 giờ |
| `owner_request_id` | uuid | Có | Đơn đã dùng ảnh này. US này luôn để null |

```mermaid
erDiagram
    users ||--o{ owner_request_documents : "tải"
    owner_requests |o--o{ owner_request_documents : "gắn (US-004)"
    owner_request_documents {
        uuid id PK
        uuid user_id FK
        varchar type
        varchar storage_key
        timestamptz quota_started_at
        uuid owner_request_id FK
    }
```

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc | Database | Hay handler kiểm |
| --- | --- | --- |
| Ảnh thuộc 1 user có thật | Khóa ngoại `user_id` | |
| Đơn được gắn có thật | Khóa ngoại `owner_request_id` | |
| Loại giấy tờ thuộc 3 loại | Không (chỉ `NOT NULL`) | Validator |
| Tối đa 20 ảnh mỗi đợt 24 giờ | Không. Index `ix_owner_request_documents_user_quota` (`user_id`, `quota_started_at`) chỉ để đếm nhanh | Handler: `LockAsync` rồi đếm lại |
| Đúng định dạng, tối đa 5.000.000 byte | Không | Validator |

### 3.3 Migration

- Có migration: **Có**. Tên dự kiến: `<YYYYMMDDHHmmss>_AddOwnerRequestDocuments`.
- Chỉ thêm 1 bảng, không sửa bảng cũ. Không có SQL thô.

### 3.4 Cách đếm lượt

`GetLatestQuotaAsync` lấy đợt mới nhất của user:

```sql
SELECT quota_started_at, count(*)
FROM owner_request_documents
WHERE user_id = @userId
GROUP BY quota_started_at
ORDER BY quota_started_at DESC
LIMIT 1
```

Câu này dùng `IgnoreQueryFilters()`: ảnh bị xóa mềm sau này vẫn tính lượt.

| Đợt mới nhất | Kết luận | `quota_started_at` của ảnh mới |
| --- | --- | --- |
| Chưa có | Còn lượt | `now` |
| `now >= started_at + 24 giờ` | Còn lượt, đếm lại từ 0 | `now` |
| Chưa hết 24 giờ, dưới 20 ảnh | Còn lượt | Giữ `started_at` của đợt |
| Chưa hết 24 giờ, đủ 20 ảnh | Hết lượt | Không lưu |

Ví dụ: ảnh 1 lúc 08:00 ngày 1 nên đợt bắt đầu 08:00. 15:00 đã đủ 20 ảnh thì báo M7. 08:00 ngày 2 mở đợt mới.

## 4. State Diagram

```mermaid
stateDiagram-v2
    state "Chưa dùng (owner_request_id null)" as unused
    state "Đã gắn với đơn (owner_request_id có giá trị)" as attached
    [*] --> unused: Tải ảnh thành công
    unused --> attached: Gửi đơn (US-IDENTITY-004)
    attached --> [*]
```

US này chỉ tạo ảnh ở trạng thái chưa dùng.

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | Route | `.RequirePermission(PermissionCodes.OwnerRequestCreate)` | `Auth.Unauthorized`, `Auth.Forbidden` |
| R2 | `UploadOwnerDocumentHandler` | Không kiểm đơn chờ duyệt hay vai trò chủ sân | |
| R3 | Endpoint, `UploadOwnerDocumentValidator` | Form có 1 trường `image`, 1 trường `type`. `type` phải là 1 trong 3 giá trị | `Identity.DocumentTypeRequired` |
| R4 | `UploadOwnerDocumentValidator`, `UploadOwnerDocumentHandler` | Validator so các byte đầu tệp với JPG, PNG, WEBP. Handler báo cùng lỗi khi Cloudinary nói tệp không phải ảnh | `Identity.DocumentImageInvalid` |
| R5 | `UploadOwnerDocumentValidator` | Không có tệp hoặc 0 byte. Quá 5.000.000 byte | `Identity.DocumentImageRequired`, `Identity.DocumentImageTooLarge` |
| R6 | `CloudinaryFileStorage`, response | `Type = "authenticated"`. Response chỉ có `documentId` | |
| R7 | `UploadOwnerDocumentHandler` | Ghi `user_id` từ `ICurrentUser`, `type` từ request | |
| R8 | `UploadOwnerDocumentHandler`, Cloudinary | Luôn thêm dòng mới, tên ảnh ngẫu nhiên nên không ghi đè | |
| R9 | `UploadOwnerDocumentHandler` | Đếm theo đợt (mục 3.4), kiểm lại sau khi khóa | `Identity.DocumentUploadTooMany` |
| R10 | Transaction behavior | Lượt chính là dòng ảnh, chỉ có khi commit | |
| R11 | Pipeline | Quyền chạy trước validator, validator chạy trước handler, handler kiểm lượt trước khi tải lên | |
| R12 | `CloudinaryFileStorage`, `GlobalExceptionHandler` | Cloudinary lỗi hoặc quá 30 giây thì ném exception, rollback, trả 500 | `Common.Unexpected` |

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/owner-requests/documents` | `.RequirePermission(PermissionCodes.OwnerRequestCreate)` | Tải 1 ảnh giấy tờ | AC-01–AC-13 |

Quy ước chung: thành công trả **200**, object không bọc. Lỗi là `ProblemDetails` có `code`, `traceId`, lỗi validate thêm `errors[]`. Request có cookie đăng nhập phải có `Origin` (hoặc `Referer`) thuộc `Cors:AllowedOrigins` hoặc cùng host, sai thì 403 `Common.OriginNotAllowed`. API chịu giới hạn tần suất chung theo IP (429 `Common.RateLimited`), không thêm giới hạn riêng.

### 6.2 Chi tiết từng API

#### POST /api/v1/owner-requests/documents

**Mục đích:** tải 1 ảnh giấy tờ, nhận mã ảnh để dùng khi gửi đơn. **AC:** AC-01–AC-13. **Quy tắc:** R1–R12.

**Quyền:** `.RequirePermission(PermissionCodes.OwnerRequestCreate)`.

**Request** (`multipart/form-data`)

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| cookie | `access_token` | string | Có | Xác định người tải |
| form | `type` | string | Có | `IDENTITY_FRONT`, `IDENTITY_BACK`, `BUSINESS_LICENSE` |
| form | `image` | file | Có | JPG, PNG hoặc WEBP, tối đa 5.000.000 byte |

```http
POST /api/v1/owner-requests/documents
Content-Type: multipart/form-data; boundary=----x

------x
Content-Disposition: form-data; name="type"

IDENTITY_FRONT
------x
Content-Disposition: form-data; name="image"; filename="cccd-truoc.jpg"
Content-Type: image/jpeg

<nội dung ảnh>
------x--
```

**Validation** (lỗi trả 422 `Validation.Failed`, chi tiết trong `errors[]`)

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `type` | Có giá trị, là 1 trong 3 loại (đúng chữ hoa) | `Identity.DocumentTypeRequired` |
| `image` | Có tệp, trên 0 byte | `Identity.DocumentImageRequired` |
| `image` | Tối đa 5.000.000 byte | `Identity.DocumentImageTooLarge` |
| `image` | Byte đầu tệp khớp bảng dưới | `Identity.DocumentImageInvalid` |

Ba luật của `image` chạy theo thứ tự trên và dừng ở lỗi đầu tiên (`Cascade(CascadeMode.Stop)`). `type` và `image` cùng sai thì báo cả 2 lỗi.

| Định dạng | Byte đầu tệp |
| --- | --- |
| JPG | `FF D8 FF` |
| PNG | `89 50 4E 47 0D 0A 1A 0A` |
| WEBP | 4 byte đầu là `RIFF`, byte 8 đến 11 là `WEBP` |

Đọc xong phải đưa stream về vị trí 0, nếu không ảnh tải lên sẽ thiếu phần đầu.

**Xử lý** (`UploadOwnerDocumentCommand(Type?, Image?) : ICommand<UploadOwnerDocumentResponse>, ISensitiveRequest`)

1. `userId = currentUser.UserId`. Không có → `Auth.Unauthorized`.
2. `GetLatestQuotaAsync(userId)`. Hết lượt → `Identity.DocumentUploadTooMany`, chưa gọi Cloudinary.
3. `storage.UploadPrivateAsync(...)` vào thư mục `owner-documents`, nhận `storageKey`. Nhận `null` (Cloudinary nói tệp không phải ảnh) → `Identity.DocumentImageInvalid`. Lỗi khác thì ném exception → 500 `Common.Unexpected`.
4. `users.LockAsync(userId)`, **rồi mới** lấy `now` từ `TimeProvider` và gọi lại `GetLatestQuotaAsync(userId)`.
5. Hết lượt → `storage.DeletePrivateAsync(storageKey, CancellationToken.None)`, trả `Identity.DocumentUploadTooMany`. Xóa lỗi thì ghi log cảnh báo, vẫn trả lỗi này.
6. Thêm `OwnerRequestDocument` với `user_id`, `type`, `storage_key`, `quota_started_at` (mục 3.4), `owner_request_id = null`.
7. Trả `documentId`. Transaction behavior lưu và commit, khóa tự mở.

Bước 4 đến 6 ném exception (database lỗi, client ngắt) thì xóa ảnh vừa tải như bước 5, rồi ném tiếp exception cũ. Lỗi lúc commit thì **không** xóa: database có thể đã lưu xong, xóa là mất ảnh thật.

**Response 200**

```json
{ "documentId": "0197f3a2-5c1e-7b44-9d0a-3f2b8c6e1a55" }
```

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Identity.DocumentUploadTooMany` | Đủ 20 ảnh trong đợt 24 giờ |
| 401 | `Auth.Unauthorized` | Chưa đăng nhập |
| 403 | `Auth.Forbidden` | Không có quyền gửi đơn, hoặc tài khoản bị khóa (chậm nhất 1 phút) |
| 403 | `Common.OriginNotAllowed` | Sai `Origin` |
| 413 | `Common.BadRequest` | Request quá 10 MB (giới hạn Kestrel có sẵn trong `Program.cs`) |
| 422 | `Validation.Failed` | Sai validation, mã lỗi từng trường nằm trong `errors[]` |
| 422 | `Identity.DocumentImageInvalid` | Byte đầu đúng nhưng Cloudinary nói tệp không phải ảnh. Mã nằm ở `code`, không có `errors[]` |
| 429 | `Common.RateLimited` | Quá giới hạn chung theo IP |
| 500 | `Common.Unexpected` | Cloudinary lỗi hoặc quá 30 giây |

Ví dụ lỗi:

```json
{
  "title": "Unprocessable Entity",
  "status": 422,
  "detail": "<câu của Validation.Failed>",
  "code": "Validation.Failed",
  "traceId": "<id>",
  "errors": [
    { "field": "image", "code": "Identity.DocumentImageTooLarge", "message": "Ảnh tối đa 5 MB." }
  ]
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as OwnerRequestEndpoints
    participant P as Pipeline
    participant H as UploadOwnerDocumentHandler
    participant S as Cloudinary
    participant DB as PostgreSQL
    C->>E: POST /api/v1/owner-requests/documents (type, image)
    Note over E: Rate limit (429), Origin (403), đăng nhập (401), quyền (403)
    E->>P: Send(UploadOwnerDocumentCommand)
    P->>P: Validate (sai: 422), BEGIN
    P->>H: Handle
    H->>DB: SELECT đợt mới nhất, số ảnh
    alt hết lượt
        H-->>C: 400 Identity.DocumentUploadTooMany
    else còn lượt
        H->>S: Tải ảnh, type = authenticated
        alt Cloudinary lỗi hoặc quá 30 giây
            S-->>H: Lỗi
            P->>DB: ROLLBACK
            P-->>C: 500 Common.Unexpected
        else Cloudinary nói không phải ảnh
            S-->>H: null
            H-->>C: 422 Identity.DocumentImageInvalid
        else tải xong
            S-->>H: storageKey
            H->>DB: SELECT users ... FOR NO KEY UPDATE
            H->>DB: SELECT lại đợt mới nhất, số ảnh
            alt vừa hết lượt
                H->>S: Xóa ảnh vừa tải
                H-->>C: 400 Identity.DocumentUploadTooMany
            else còn lượt
                H->>DB: INSERT owner_request_documents
                P->>DB: SaveChanges + COMMIT
                E-->>C: 200 {documentId}
            end
        end
    end
```

## 7. Activity Diagram

```mermaid
flowchart TD
    A[Nhận type và image] --> B{Đăng nhập, có quyền?}
    B -- Không --> B1[401 hoặc 403]
    B -- Có --> C{type và image hợp lệ?}
    C -- Không --> C1[422]
    C -- Có --> D{Còn lượt?}
    D -- Không --> D1[400 DocumentUploadTooMany]
    D -- Có --> E[Tải lên Cloudinary, riêng tư]
    E --> F{Thành công?}
    F -- Lỗi --> F1[500, không tính lượt]
    F -- Không phải ảnh --> F2[422 DocumentImageInvalid]
    F -- Có --> G[Khóa dòng user, đếm lại]
    G --> H{Còn lượt?}
    H -- Không --> H1[Xóa ảnh vừa tải] --> D1
    H -- Có --> I[Lưu ảnh, commit, mở khóa]
    I --> J[200 documentId]
```

## 8. Error Codes

| Code | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`) | Tiếng Anh (`ErrorMessages.resx`) | Thông báo US | API |
| --- | --- | --- | --- | --- | --- |
| `Identity.DocumentImageRequired` | 422 | Vui lòng chọn ảnh. | Please choose an image. | M3 | Tải ảnh |
| `Identity.DocumentImageInvalid` | 422 | Chỉ nhận ảnh JPG, PNG hoặc WEBP. | Only JPG, PNG or WEBP images are accepted. | M4 | Tải ảnh |
| `Identity.DocumentImageTooLarge` | 422 | Ảnh tối đa 5 MB. | The image must be 5 MB or smaller. | M5 | Tải ảnh |
| `Identity.DocumentTypeRequired` | 422 | Vui lòng chọn loại giấy tờ. | Please choose a document type. | M6 | Tải ảnh |
| `Identity.DocumentUploadTooMany` | 400 | Bạn đã tải quá nhiều ảnh. Vui lòng thử lại sau. | You have uploaded too many images. Please try again later. | M7 | Tải ảnh |

Mã dùng lại: `Auth.Unauthorized` (M1), `Auth.Forbidden` (M2), `Common.Unexpected` (M8), `Common.OriginNotAllowed`, `Common.RateLimited`, `Common.BadRequest`, `Validation.Failed`.

`DocumentUploadTooMany` trả 400 giống `Identity.CodeRequestTooMany`, để phân biệt với 429 của giới hạn tần suất.

## 9. Concurrency & Transaction

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| Bấm tải 2 lần cùng một ảnh, còn đủ lượt | Không chặn (R8) | 2 mã ảnh, tính 2 lượt |
| Đã 19 ảnh, 2 thiết bị cùng tải | Khóa dòng user, đếm lại sau khi khóa | 1 lần 200, lần kia M7. Tổng 20 ảnh |
| 2 thiết bị cùng tải ảnh đầu tiên của đợt mới | Khóa dòng user, đếm lại sau khi khóa | Cả 2 thành công, chung 1 đợt |
| 2 người cùng tải một lúc | Khóa theo từng user | Cả 2 thành công, không chờ nhau |
| Refresh hoặc đổi mật khẩu đúng lúc tải ảnh | Cùng khóa 1 dòng user, chỉ khóa 1 dòng nên không deadlock | Một bên chờ rất ngắn |
| Đã lên Cloudinary nhưng khóa hoặc đếm lại bị lỗi, hoặc client ngắt lúc đó | `try/catch` trong handler xóa ảnh vừa tải | Không có mã ảnh, không tính lượt, không còn ảnh thừa |
| Đã lên Cloudinary nhưng commit lỗi hoặc server dừng | Không chặn | Không có mã ảnh, không tính lượt. Có thể còn ảnh thừa trên Cloudinary (mục 12) |

Transaction behavior mở transaction trước khi vào handler, nên lúc tải lên Cloudinary **vẫn giữ 1 kết nối database**, nhưng **chưa giữ khóa** nào. Timeout 30 giây để kết nối không bị giữ quá lâu.

Lúc xóa ảnh thừa thì **đang giữ khóa user**: đăng nhập, refresh, đổi mật khẩu của chính người đó phải chờ. Vì vậy lệnh xóa chỉ chờ tối đa 5 giây, quá thì ghi log và để ảnh lại cho US dọn ảnh.

```mermaid
sequenceDiagram
    participant A as Điện thoại 1
    participant DB as PostgreSQL
    participant B as Điện thoại 2
    Note over A,B: Đang có 19 ảnh. Cả hai đã qua lần kiểm 1 và tải lên xong
    A->>DB: Khóa user, đếm: 19
    B->>DB: Khóa user (chờ)
    A->>DB: INSERT ảnh 20, COMMIT
    DB-->>B: Có khóa
    B->>DB: Đếm lại: 20
    B->>B: Xóa ảnh vừa tải, trả M7
```

## 10. Test Plan

Mỗi test gắn `[Trait("Spec", "TDD-IDENTITY-003/Txx")]`.

Integration test dùng `FakeFileStorage` thay Cloudinary: nhớ ảnh đã tải và đã xóa, ném lỗi được, dừng chờ được. Ảnh test là mảng byte có phần đầu đúng định dạng.

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-04, R3, `DocumentTypeRequired` | Unit | Validator, ảnh đúng | `type` null, trống, `DRIVER_LICENSE`, `0` | `DocumentTypeRequired` cả 4 |
| T02 | AC-05, R4, `DocumentImageInvalid` | Unit | Validator | Byte đầu của HEIC, PDF, EXE (`4D 5A`), SVG, tệp 2 byte, `RIFF` nhưng không có `WEBP` | `DocumentImageInvalid` cả 6 |
| T03 | AC-01, R4 | Unit | Validator | Byte đầu của JPG, PNG, WEBP | Hợp lệ, stream về vị trí 0 |
| T04 | AC-06, R5, `DocumentImageRequired`, `DocumentImageTooLarge` | Unit | Validator | null, 0 byte, 5.000.000 byte, 5.000.001 byte | `DocumentImageRequired` x2, hợp lệ, `DocumentImageTooLarge` |
| T05 | R3, R5 | Unit | Validator | `type` null kèm ảnh null. Tệp EXE 6 MB | Lần 1 có 2 lỗi. Lần 2 chỉ có `DocumentImageTooLarge` |
| T06 | R9, `DocumentUploadTooMany` | Unit | Đợt bắt đầu 08:00, đủ 20 ảnh, giờ là 15:00 | Handle | `DocumentUploadTooMany`, không gọi `UploadPrivateAsync` |
| T07 | R9 | Unit | Đợt bắt đầu 08:00 ngày 1, đủ 20 ảnh | Handle lúc 07:59:59, rồi 08:00:00 ngày 2 | `DocumentUploadTooMany`. Thành công, `quota_started_at` là 08:00 ngày 2 |
| T08 | R7, R9 | Unit | Chưa có ảnh, rồi đợt có 5 ảnh | Handle | Đợt mới là `now`. Lần sau giữ `quota_started_at` cũ. Đúng `user_id`, `type`, `owner_request_id` null |
| T09 | R9 | Unit | Lần đếm 1 trả 19, lần đếm 2 trả 20 | Handle, làm lại với hàm xóa ném lỗi | `DocumentUploadTooMany` cả 2, có gọi `DeletePrivateAsync` đúng key, không thêm dòng. Thứ tự gọi: tải lên, khóa, đếm lại |
| T10 | AC-07, R6 | Unit | `CloudinaryFileStorage` | Dựng tham số tải và xóa riêng tư | Cả 2 có `type = authenticated`. Hàm công khai cũ không đổi |
| T11 | AC-01, R3, R6 | Integration | Khách đã đăng nhập | Tải mặt trước (JPG), mặt sau (PNG), giấy phép (WEBP), mỗi ảnh 2 MB | 200 x3, 3 `documentId` khác nhau. Body chỉ có `documentId` |
| T12 | AC-02, R1 | Integration | Chưa đăng nhập, rồi tài khoản admin | Tải ảnh đúng | 401 `Auth.Unauthorized`, 403 `Auth.Forbidden`. Không gọi nơi lưu |
| T13 | AC-03, R2 | Integration | Khách có đơn `PENDING`, chủ sân kèm vai trò khách hàng | Mỗi người tải 1 ảnh | 200 cả 2 |
| T14 | AC-04, R3 | Integration | Đã đăng nhập | Không gửi `type`, rồi `type` là `bằng lái xe` | 422 x2, `errors[0].code` là `DocumentTypeRequired` |
| T15 | AC-05, R4 | Integration | Đã đăng nhập | `cccd.heic`, `cccd.pdf`, tệp EXE tên `cccd.jpg` khai `image/jpeg` | 422 `DocumentImageInvalid` x3, không có dòng nào |
| T16 | AC-06, R5 | Integration | Đã đăng nhập | 5.000.000 byte, 5.000.001 byte, 0 byte, form chỉ có `type` | 200, 422 `DocumentImageTooLarge`, 422 `DocumentImageRequired` x2 |
| T17 | AC-08, R7 | Integration | An và Bình | An tải mặt trước, mặt sau. Bình tải giấy phép | 3 dòng đúng `user_id` và `type`, `owner_request_id` null |
| T18 | AC-09, R8 | Integration | Đã đăng nhập | Tải mặt trước 2 lần cùng 1 ảnh | 2 mã, 2 `storage_key` khác nhau. Không ảnh nào bị xóa khỏi nơi lưu |
| T19 | AC-10, R9 | Integration | An tải 20 ảnh đủ 3 loại, đều 200 | An tải ảnh 21, Bình tải 1 ảnh. Lùi `quota_started_at` của An 24 giờ trong database, An tải tiếp | 400 `DocumentUploadTooMany`, 200, 200. Đợt mới của An có 1 ảnh |
| T20 | AC-11, R10 | Integration | An gửi sai định dạng 5 lần | Tải 20 ảnh đúng, rồi 1 ảnh nữa | 200 x20, 400 `DocumentUploadTooMany` |
| T21 | AC-12, R11 | Integration | An đã đủ 20 ảnh | Tải ảnh 6 MB, rồi 2 MB | 422 `DocumentImageTooLarge`, 400 `DocumentUploadTooMany` |
| T22 | AC-13, R10, R12 | Integration | An có 19 ảnh, nơi lưu ném lỗi | Tải 1 ảnh, cho nơi lưu chạy lại, tải 1 ảnh | 500 `Common.Unexpected`, vẫn 19 dòng. Rồi 200, 20 dòng |
| T23 | Đồng thời, R9 | Integration | An có 19 ảnh. Nơi lưu giữ cả 2 request tới khi cả hai đã tải lên | 2 request song song | 1 lần 200, 1 lần `DocumentUploadTooMany`. 20 dòng, nơi lưu bị xóa đúng 1 ảnh |
| T24 | Đồng thời | Integration | Nơi lưu đang giữ request của An | Test khóa dòng user của An bằng `FOR NO KEY UPDATE NOWAIT` rồi nhả. Bình tải 1 ảnh | Khóa được ngay, Bình 200 khi An còn chờ. Thả An ra thì An 200 |
| T25 | R1 | Integration | An đang đăng nhập, bị `Banned`, xóa cache `permissions:{userId}` | Tải ảnh | 403 `Auth.Forbidden`. Ảnh cũ vẫn còn |
| T26 | AC-07, R6 | Thủ công | Cloudinary của môi trường dev | Tải 1 ảnh, xem trên trang quản lý, mở địa chỉ không chữ ký bằng trình duyệt ẩn danh | Ảnh ở chế độ `authenticated`, không xem được |
| T27 | US mục 9 | Thủ công | API chạy bằng Kestrel (test server trong bộ nhớ không áp giới hạn 10 MB) | Gửi thẳng tệp 50 MB | 413, không có dòng mới |
| T28 | R12 | Unit | `CloudinaryFileStorage`, HTTP client giả không bao giờ trả lời | Gọi `UploadPrivateAsync` với timeout tải lên rất ngắn, có truyền token chưa bị hủy | Ném `OperationCanceledException`, không treo. Mặc định là 30 giây |
| T29 | R10, mục 9 | Unit | Tải lên xong, đếm lại bị lỗi. Làm lại với hàm xóa cũng lỗi | Handle | Ném đúng exception của lần đếm cả 2, có gọi `DeletePrivateAsync` đúng key, không thêm dòng |
| T30 | R4, R10, `DocumentImageInvalid` | Unit, Integration | Nơi lưu trả `null` | Handle, rồi gọi API | `DocumentImageInvalid`, không khóa, không thêm dòng. API trả 422, mã nằm ở `code` |
| T31 | R4, R12 | Unit | HTTP client giả trả 400 `Invalid image file`, 400 `Failed to ping image`, 400 lỗi khác, 401, 500 | Gọi `UploadPrivateAsync` | 2 ca đầu trả `null`. 3 ca sau ném exception |
| T32 | Mục 9 | Unit | HTTP client giả không bao giờ trả lời | Gọi `DeletePrivateAsync` với timeout xóa rất ngắn | Ném exception, không treo. Mặc định là 5 giây |

## 11. External API

Cloudinary, qua `CloudinaryDotNet` 1.28.0 có sẵn. Không thêm package, không thêm cấu hình.

| Hàm | Gọi | Tham số chính |
| --- | --- | --- |
| `UploadPrivateAsync(FileUpload, ct)` trả `storageKey`, hoặc `null` khi tệp không phải ảnh | `UploadAsync(ImageUploadParams)` | `Type = "authenticated"`, `Folder = "{FolderPrefix}/owner-documents"`, không đặt `PublicId` |
| `DeletePrivateAsync(storageKey, ct)` | `DestroyAsync(DeletionParams)` | `Type = "authenticated"`. Thiếu thì Cloudinary tìm ảnh công khai và không xóa được |

- `UploadPrivateAsync` vẫn qua `Validate` có sẵn. Handler truyền tên tệp và content type theo định dạng đã nhận dạng, không truyền giá trị client gửi.
- Timeout 30 giây khi tải lên: tạo `CancellationTokenSource.CreateLinkedTokenSource(ct)`, gọi `CancelAfter(30 giây)`, truyền token đó vào `UploadAsync`. Không dựa vào `Api.Timeout`, vì SDK 1.28.0 bỏ qua nó khi có truyền token. Mốc thời gian phải đổi được trong test.
- Timeout 5 giây khi xóa: dùng `Api.Timeout`, vì `DestroyAsync` không nhận token.
- Tệp không phải ảnh: HTTP 400 kèm câu `Invalid image file` hoặc `Failed to ping image` (thử trên Cloudinary dev ngày 2027-01-02 với JPG và PNG hỏng). Chỉ nhận đúng 2 câu này, mọi lỗi khác là lỗi nơi lưu, để lỗi của hệ thống không bị báo thành lỗi của khách.
- Không tự thử lại khi lỗi. Khách bấm tải lại.
- US-IDENTITY-005 tạo link có hạn từ `storage_key` bằng `DownloadPrivate(..., type, expiresAt)` của cùng SDK.

## 12. Rủi ro & câu hỏi

| # | Nội dung | Trạng thái |
| --- | --- | --- |
| 1 | `users.LockAsync` nằm ở TDD-IDENTITY-002 (PR #84), chưa có trên `develop` | PR #84 phải merge trước khi code TDD này. Không viết lại hàm |
| 2 | Ảnh thừa trên Cloudinary khi commit lỗi, server dừng, hết 30 giây lúc tải lên, hoặc xóa lỗi | Chấp nhận. US khác viết job dọn: liệt kê thư mục `owner-documents`, xóa ảnh không có dòng trong database và đã cũ hơn 24 giờ |
| 3 | WEBP có phần đầu đúng nhưng bên trong hỏng: Cloudinary trả 500 `General Error`, giống hệt lúc Cloudinary gặp sự cố, nên khách thấy M8 thay vì M4. JPG và PNG hỏng thì báo đúng M4 | Chấp nhận. Không có mã ảnh, không tính lượt |
| 4 | Giữ 1 kết nối database trong lúc tải lên Cloudinary | Chấp nhận, có timeout 30 giây. Đông người tải cùng lúc thì xem lại |
| 5 | Tệp trên 10 MB trả 413 với câu chung, không phải M5 | Đúng US mục 9: màn hình tự kiểm và báo M5 trước khi gửi, hệ thống chỉ cần từ chối |
| 6 | `Cloudinary:MaxFileSizeBytes` đặt nhỏ hơn 5.000.000 thì ảnh hợp lệ bị lỗi 500 | Giữ mặc định 5.000.000 ở mọi môi trường |

## 13. References

- US: `docs/stories/US-IDENTITY-003-tai-anh-giay-to.md`
- US liên quan: US-IDENTITY-004 (gắn ảnh vào đơn), US-IDENTITY-005 và US-IDENTITY-007 (xem ảnh)
- TDD liên quan: TDD-IDENTITY-002 (`LockAsync`)
- ADR: ADR-005 (UTC), ADR-007 (khóa dòng), ADR-008 (lỗi song ngữ), ADR-009 (nhiều vai trò)
- Database: `docs/database/overview.md`
- Code mẫu: `endpoints/FavoriteEndpoints.cs`, `features/favorites/AddFavoriteFacility.cs`, `persistence/configurations/FacilityImageConfiguration.cs`, `services/CloudinaryFileStorage.cs`

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-30 | nhattam3101 | Tạo mới |
| 2 | 2027-01-02 | kelangthang | Sửa theo review vòng 1: timeout khi tải lên đặt trên token (mục 11). Thêm T28 |
| 3 | 2027-01-02 | kelangthang | Xóa ảnh vừa tải khi khóa hoặc đếm lại bị lỗi. JPG, PNG hỏng báo M4. Lệnh xóa chờ tối đa 5 giây, ghi rõ lúc xóa có giữ khóa. Thêm T29–T32 |
