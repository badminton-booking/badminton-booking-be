---
id: TDD-<CỤM>-<NNN>
story: US-<CỤM>-<NNN>
status: draft
author: <github username>
reviewer: <github username>
version: 1
updated: <yyyy-mm-dd>
---

# TDD-<CỤM>-<NNN>: <Tên tính năng>

## 1. Context & Goals

### 1.1 Problem

<!-- Hiện trạng code (đã có gì, thiếu gì), vì sao cần làm. Dẫn US. -->

### 1.2 Goals

- 

### 1.3 Non-goals

<!-- Lấy từ "Ngoài phạm vi" của US + những thứ kỹ thuật cố ý không làm. -->

- 

## 2. Architecture

### 2.1 File tạo mới / sửa

<!-- Theo CONTRIBUTING.md mục 2. Đường dẫn tính từ be_rallyhubv2/. -->

| Project | File | Tạo / Sửa | Nội dung |
| --- | --- | --- | --- |
| application | `features/<cụm>/<Cụm>Dtos.cs` | | `XRequest`, `XResponse` |
| application | `features/<cụm>/<Cụm>Errors.cs` | | Mã lỗi mục 8 |
| application | `features/<cụm>/<UseCase>.cs` | | `XCommand` + `XValidator` + `XHandler` |
| domain | `repositories/IXxxRepository.cs` | | |
| infrastructure | `persistence/repositories/XxxRepository.cs` | | |
| api | `endpoints/<Cụm>Endpoints.cs` | | Route, quyền |
| application | `common/ErrorMessages.resx`, `ErrorMessages.vi.resx` | Sửa | Câu lỗi mục 8 |
| tests.unit | `features/<cụm>/<UseCase>Tests.cs` | | Test Plan loại Unit |
| tests.integration | `api/<Cụm>ApiTests.cs` | | Test Plan loại Integration |

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE[Frontend] -->|HTTP + cookie| EP[<Cụm>Endpoints]
    EP -->|ISender| PL[Pipeline: Log → Validate → Constraint → Transaction]
    PL --> H[Handler]
    H --> R[Repository]
    R --> DB[(PostgreSQL)]
```

### 2.3 Ghi chú thiết kế

<!-- Quyết định kỹ thuật + lý do. Quyết định lớn (ảnh hưởng nhiều tính năng) thì đề xuất ADR mới. -->

- 

## 3. Data Model

<!-- Chỉ phần THAY ĐỔI. Không có thay đổi: "Không áp dụng: dùng bảng có sẵn <tên>, không sửa entity". -->

### 3.1 Entity / bảng

| Entity (bảng) | Thay đổi | Chi tiết |
| --- | --- | --- |
| | Thêm / Sửa / Không đổi | |

### 3.2 Ràng buộc: ai đảm bảo

<!-- Xem docs/database/overview.md mục 3. -->

| Ràng buộc | Database (tên constraint/index) | Hay handler kiểm |
| --- | --- | --- |
| | | |

### 3.3 Migration

- Có migration: **Có / Không**. Tên dự kiến: `<YYYYMMDDHHmmss>_<Ten>`.
- Ràng buộc viết SQL thô (nếu có): <mô tả>.

<!-- Có bảng mới thì thêm erDiagram. -->

## 4. State Diagram

<!-- "Không áp dụng" nếu không có trạng thái. -->

```mermaid
stateDiagram-v2
    [*] --> A
```

## 5. Business Rules → nơi thực hiện

<!-- Mỗi R trong US 1 dòng. Không được sót R nào. -->

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | Validator / Handler / Database | | `<Cụm>.<ĐiềuGì>` |

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/<route>` | `.RequirePermission(PermissionCodes.X)` / `.RequireAuthorization()` / công khai | | AC-01 |

Quy ước chung (giữ nguyên cho mọi tính năng):

- Thành công có dữ liệu: **200** trả thẳng object (không bọc). Thành công không dữ liệu: **204**. Tạo mới: theo quyết định ở mục 2.3.
- Danh sách: `?page=&pageSize=` (mặc định 10, tối đa 100), trả `PagedResult<T>`.
- Lỗi: `ProblemDetails` có `code`, `traceId`; lỗi validate thêm `errors[]` (mẫu JSON ở `docs/templates/README.md` mục 5).
- JSON camelCase. Thời điểm ISO 8601 có offset (lưu UTC). Ngày `yyyy-MM-dd`, giờ `HH:mm`. Tiền là số nguyên, đơn vị đồng.
- Đăng nhập bằng cookie HttpOnly; request ghi phải có `Origin` thuộc `Cors:AllowedOrigins`.

### 6.2 Chi tiết từng API

<!-- Lặp khối dưới cho MỖI API. Thiếu phần nào là TDD không đạt. -->

#### <METHOD> /api/v1/<route>

**Mục đích:** <1–2 câu>. **AC:** AC-01, AC-02. **Quy tắc:** R1, R2.

**Quyền:** <permission / đăng nhập / công khai>.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| path / query / body | | | | |

```json
{ }
```

**Validation** (lỗi trả 422 `Validation.Failed`, chi tiết trong `errors[]`)

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| | | `<Cụm>.<ĐiềuGì>` |

**Xử lý**

1. 
2. <transaction, khóa dòng, gì được ghi>

**Response 200 / 204**

```json
{ }
```

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 401 | (mặc định) | Chưa đăng nhập |
| 403 | (mặc định) | Thiếu quyền |
| | `<Cụm>.<ĐiềuGì>` | |

Ví dụ lỗi:

```json
{
  "title": "<Reason phrase>",
  "status": 404,
  "detail": "<câu trong ErrorMessages.vi.resx>",
  "code": "<Cụm>.<ĐiềuGì>",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as <Cụm>Endpoints
    participant P as Pipeline
    participant H as <UseCase>Handler
    participant R as <Xxx>Repository
    participant DB as PostgreSQL
    C->>E: <METHOD> /api/v1/<route>
    E->>E: Kiểm cookie + quyền
    E->>P: Send(<X>Command)
    P->>P: Validate (sai → 422)
    P->>H: Handle
    H->>R: <thao tác>
    R->>DB: <SQL chính>
    alt <lỗi nghiệp vụ>
        H-->>E: Result.Failure(<Cụm>.<ĐiềuGì>)
        E-->>C: <HTTP> ProblemDetails
    else thành công
        P->>DB: SaveChanges + COMMIT
        E-->>C: <200 / 204>
    end
```

## 7. Activity Diagram

<!-- Cho luồng nhiều nhánh (tiền, trạng thái, đồng thời). "Không áp dụng" nếu mọi API đều thẳng. -->

## 8. Error Codes

<!-- Mọi mã lỗi MỚI. Phải thêm vào cả 2 file .resx và AllCodes() trong ErrorMessagesTests. -->

| Code | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`) | Tiếng Anh (`ErrorMessages.resx`) | Thông báo US | API |
| --- | --- | --- | --- | --- | --- |
| `<Cụm>.<ĐiềuGì>` | | | | M1 | |

## 9. Concurrency & Transaction

<!-- Bấm 2 lần? 2 người cùng lúc? Khóa gì, theo thứ tự nào (ADR-007)? Không có rủi ro: "Không áp dụng" + lý do. -->

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| | | |

## 10. Test Plan

<!--
Leader duyệt test NGAY TẠI ĐÂY. Code và test viết sau, theo đúng bảng này.
- Mỗi AC ≥ 1 test. Mỗi R ≥ 1 test. Mỗi mã lỗi mới ≥ 1 test.
- Unit: logic handler/validator (repository giả). Integration: HTTP thật + PostgreSQL (Testcontainers).
- Mỗi test trong code gắn [Trait("Spec", "TDD-<CỤM>-<NNN>/Txx")].
-->

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-01 | Integration | | | |

## 11. External API

<!-- "Không áp dụng" nếu không gọi dịch vụ ngoài. -->

## 12. Rủi ro & câu hỏi

<!-- Câu hỏi còn mở ghi [Cần xác nhận]. Phải hết [Cần xác nhận] trước khi approved. -->

| # | Nội dung | Trạng thái |
| --- | --- | --- |

## 13. References

- US: `docs/stories/US-<CỤM>-<NNN>-<slug>.md`
- ADR: 
- Database: `docs/database/overview.md`
- Code mẫu: 

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | | | Tạo mới |
