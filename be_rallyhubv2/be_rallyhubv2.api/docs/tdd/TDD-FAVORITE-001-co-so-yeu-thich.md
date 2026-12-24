---
id: TDD-FAVORITE-001
story: US-FAVORITE-001
status: in-review
author: white230906
reviewer: white230906
version: 2
updated: 2026-12-21
---

# TDD-FAVORITE-001: Cơ sở yêu thích

## 1. Context & Goals

### 1.1 Problem

- Khách muốn tìm lại cơ sở mình từng đánh (sân tốt, giá hợp lý, gần nhà) nhưng phải tìm lại từ đầu. Hệ thống cần tính năng **cơ sở yêu thích** để khách đánh dấu và xem lại nhanh.
- Về kỹ thuật: đã có entity `FavoriteFacility`, `FavoriteFacilityConfiguration` và `DbSet`. Chưa có endpoint, use case và repository.

Thực hiện **US-FAVORITE-001**.

### 1.2 Goals

- Khách hàng thêm một cơ sở vào danh sách yêu thích.
- Khách hàng bỏ một cơ sở khỏi danh sách yêu thích.
- Khách hàng xem danh sách cơ sở mình đã thích, phân trang mặc định 10, tối đa 100 mỗi trang.
- Phân quyền theo permission mới `favorite_facility.manage`, chỉ gán cho role Customer. Chủ sân và staff dùng được vì vẫn giữ role Customer (ADR-009).

### 1.3 Non-goals

- Thông báo, gợi ý cơ sở, thống kê lượt thích.
- Cho biết một cơ sở đã được thích hay chưa khi xem cơ sở: thuộc US xem cơ sở (chưa viết).
- Cơ sở đang hoạt động quay về nháp, chờ duyệt, bị từ chối: không xảy ra, luồng cơ sở không đi lùi (xem mục 2.3).
- Yêu thích theo từng sân: R3 quy định đối tượng là cơ sở.
- Không tạo bảng, không tạo migration: đã có entity, configuration, khóa ngoại và unique index.

## 2. Architecture

### 2.1 File tạo mới / sửa

| Project           | File                                                        | Tạo / Sửa | Nội dung                                                                                         |
| ----------------- | ----------------------------------------------------------- | --------- | ------------------------------------------------------------------------------------------------ |
| api               | `endpoints/FavoriteEndpoints.cs`                            | Tạo       | Carter, 3 route, `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` ở group, `ISender` |
| application       | `features/favorite/FavoriteErrors.cs`                       | Tạo       | Mã lỗi `Favorite.*`                                                                              |
| application       | `features/favorite/FavoriteDtos.cs`                         | Tạo       | `FavoriteFacilityResponse`                                                                       |
| application       | `features/favorite/AddFavoriteFacility.cs`                  | Tạo       | Command + Validator + Handler                                                                    |
| application       | `features/favorite/RemoveFavoriteFacility.cs`               | Tạo       | Command + Validator + Handler                                                                    |
| application       | `features/favorite/ListFavoriteFacility.cs`                 | Tạo       | Query + Handler (không cần Validator, xem mục 6.2 GET)                                           |
| domain            | `repositories/IFavoriteFacilityRepository.cs`               | Tạo       | Hợp đồng truy vấn và ghi bảng yêu thích                                                          |
| infrastructure    | `persistence/repositories/FavoriteFacilityRepository.cs`    | Tạo       | Cài đặt: tìm kể cả đã xóa, Restore, Soft Delete, danh sách phân trang                            |
| domain            | `PermissionCodes.cs`                                        | Sửa       | Thêm `FavoriteFacilityManage = "favorite_facility.manage"`                                       |
| infrastructure    | `persistence/seeding/ReferenceDataSeeder.cs`                | Sửa       | Thêm permission vào danh mục, gán cho role Customer                                              |
| application       | `common/ErrorMessages.resx`, `common/ErrorMessages.vi.resx` | Sửa       | Câu EN/VI cho 4 mã `Favorite.*` (mục 8)                                                          |
| application       | `common/ConstraintViolationBehavior.cs`                     | Sửa       | Thêm `ux_favorite_facilities_user_facility` vào `ConstraintErrorMap` → `Favorite.AlreadyExists`  |
| tests.unit        | `abstractions/ErrorMessagesTests.cs`                        | Sửa       | Thêm 4 mã Favorite vào `AllCodes()`                                                              |
| tests.unit        | `features/AddFavoriteFacilityTests.cs`                      | Tạo       | Validator, M3, M5, Restore                                                                       |
| tests.unit        | `features/RemoveFavoriteFacilityTests.cs`                   | Tạo       | Validator, đúng chính chủ, M4 khi 0 dòng                                                         |
| tests.unit        | `features/ListFavoriteFacilityTests.cs`                     | Tạo       | Đúng chính chủ, kết quả phân trang                                                               |
| tests.integration | `api/FavoriteApiTests.cs`                                   | Tạo       | HTTP, quyền, phân trang, đồng thời với PostgreSQL                                                |

### 2.2 Luồng tổng

```mermaid
flowchart TD
    FE[Frontend] -->|HTTP + Cookie| MW

    subgraph API[ASP.NET Core HTTP Pipeline]
        MW[Middleware & Routing] --> AUTHN[Authentication]
        AUTHN --> AUTHZ[Authorization]
    end

    AUTHZ -->|Authorized| EP[FavoriteEndpoints]
    AUTHZ -->|Rejected| ERR[401 / 403]

    EP -->|ISender.Send| LOG

    subgraph PIPE[MediatR Pipeline]
        LOG[Logging] --> VAL[Validation]
        VAL --> CV[ConstraintViolation]
        CV --> TX[Transaction - nếu áp dụng]

        TX -.-> CV
        CV -.-> VAL
        VAL -.-> LOG
    end

    TX --> H[Handler]
    H --> R[Repository]
    R --> DB[(PostgreSQL)]

    DB -. Data .-> R
    R -. Data .-> H
    H -. Result .-> TX
    LOG -. Result .-> EP
    EP -. HTTP Response .-> MW
    MW -. 200 / 204 / ProblemDetails .-> FE

    ERR -. HTTP Response .-> FE
```

### 2.3 Ghi chú thiết kế và quyết định đã chốt

- Xác thực bằng cookie JWT, phân quyền theo permission `favorite_facility.manage` gán cho role Customer. Không kiểm role trong handler (ADR-009).
- `UserId` lấy từ `ICurrentUser`, không nhận từ client. Mọi thao tác giới hạn theo `UserId` hiện tại.
- POST trả **204 không body** (không phải 201): không có tài nguyên mới cần trả về.
- M1, M2 dùng câu chung `Auth.Unauthorized`, `Auth.Forbidden`. Nghĩa tương đương câu trong US nên không sửa US (leader chốt 2026-12-21, `AGENTS.md`).
- Thời điểm "lần thích gần nhất" là `CreatedAt`. Restore **ghi đè** `CreatedAt` và `UpdatedAt` bằng giờ hiện tại để cơ sở thích lại lên đầu danh sách và dùng được index `ix_favorite_facilities_user_created_at`. Không thêm cột, không migration (leader chốt 2026-12-21).
- Cơ sở đã thích rồi chuyển tạm ngưng, khách POST lại: trả **M3** (đã có trong danh sách), không phải M5 (leader chốt 2026-12-21).
- Không khóa dòng Facility khi thêm hoặc bỏ thích: ca khách bỏ thích đúng lúc cơ sở bị xóa là hiếm, kết quả cuối vẫn đúng (leader chốt 2026-12-21).
- Luồng cơ sở chỉ đi tiến: nháp → chờ duyệt → duyệt (Active) hoặc từ chối; Active ↔ tạm ngưng. Không đi lùi về nháp hoặc chờ duyệt. Vì vậy chỉ cơ sở Active được thêm, và danh sách chỉ có cơ sở Active, tạm ngưng (hiện, `isActive = false`) hoặc đã xóa (ẩn) (leader chốt 2026-12-21).

## 3. Data Model

### 3.1 Entity / bảng

Không thay đổi dữ liệu. Dùng lại:

| Entity (bảng)                                | Thay đổi  | Chi tiết                                                      |
| -------------------------------------------- | --------- | ------------------------------------------------------------- |
| FavoriteFacility                             | Không đổi | Quan hệ khách - cơ sở, xóa mềm bằng `IsDeleted`              |
| Facility                                     | Không đổi | Kiểm trạng thái, lấy tên và địa chỉ                           |
| FacilityImage                                | Không đổi | Ảnh bìa (`IsCover = true`, chưa xóa)                          |
| User, UserRole, Role, Permission, RolePermission | Không đổi | Dùng lại cơ chế phân quyền; chỉ thêm 1 permission vào dữ liệu seed |

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc                                                       | Database (tên constraint/index)                                         | Hay handler kiểm                                                                                                                                  |
| --------------------------------------------------------------- | ----------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| Mỗi cặp khách - cơ sở một dòng (R5)                             | `ux_favorite_facilities_user_facility` (unique thường, không partial)   | Handler tìm dòng hiện có (kể cả đã xóa) trước khi ghi → M3. Hai request cùng lúc: index chặn, `ConstraintViolationBehavior` dịch thành M3          |
| Chỉ thao tác danh sách của chính mình (R2)                      | Không có (FK không bảo đảm quyền sở hữu)                                | Mọi truy vấn lọc theo `UserId` từ `ICurrentUser`                                                                                                  |
| Chỉ bỏ cơ sở đang có trong danh sách (R6)                       | Không có                                                                | UPDATE có điều kiện `UserId`, `FacilityId`, `IsDeleted = false`; 0 dòng → M4                                                                      |
| Cơ sở tạm ngưng vẫn hiện, bỏ thích được; cơ sở đã xóa ẩn (R8, R9) | Không có                                                                | Global Query Filter loại Facility đã xóa. Không lọc `Status` khi xem danh sách và khi bỏ thích                                                    |
| Chỉ thêm cơ sở Active (R4)                                      | Không có                                                                | Handler kiểm `Status == FacilityStatus.Active`, tồn tại, chưa xóa; không đạt → M5                                                                 |
| Thích gần nhất đứng đầu, thích lại lên đầu (R10)                | `ix_favorite_facilities_user_created_at` (chỉ hỗ trợ tốc độ)            | Restore ghi đè `CreatedAt`. Sắp xếp `CreatedAt DESC, FacilityId ASC`                                                                              |
| Phân trang mặc định 10, tối đa 100 (R11)                        | Không có                                                                | Dùng `PaginationRequest` hiện có. `TotalCount` và `Items` cùng bộ lọc. `OrderBy` trước `Skip/Take`                                                |
| Chỉ tài khoản đã xác thực có role Customer (R1)                 | Không có                                                                | **Không phải handler.** `RequirePermission(FavoriteFacilityManage)` kiểm quyền. Tài khoản `Banned` mất quyền qua `PermissionRepository`. Cache quyền 1 phút. Handler không kiểm role |

### 3.3 Migration

- Có migration: **Không**.
- SQL thô: không có.

## 4. State Diagram

```mermaid
stateDiagram-v2
    state "Chưa từng thích" as New
    state "Đang thích" as Active
    state "Đã bỏ thích" as Removed

    [*] --> New

    New --> Active : Thêm (INSERT) khi cơ sở Active
    Active --> Removed : Bỏ thích (Soft Delete)
    Removed --> Active : Thích lại (Restore) khi cơ sở Active

    Active --> Active : Thêm trùng - M3
    Removed --> Removed : Bỏ tiếp - M4
    New --> New : Bỏ khi chưa thích - M4
    New --> New : Thêm khi cơ sở không Active - M5
    Removed --> Removed : Thêm khi cơ sở không Active - M5
```

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở                              | Cách                                                                                                   | Lỗi khi vi phạm                             |
| ------------ | ---------------------------------------- | ------------------------------------------------------------------------------------------------------ | ------------------------------------------- |
| R1           | Authentication, Authorization            | Cookie + `RequirePermission(FavoriteFacilityManage)`. Role Customer có quyền; admin-only không có       | 401 `Auth.Unauthorized` (M1), 403 `Auth.Forbidden` (M2) |
| R2           | Handler, Repository                      | `UserId` từ `ICurrentUser`, mọi truy vấn lọc theo `UserId`                                             | Không có lỗi riêng (người khác không thấy dòng của mình, DELETE trả M4) |
| R3           | Endpoint, DTO, Repository                | Route nhận `facilityId`, một dòng mỗi cơ sở, không có `courtId`                                        | Không áp dụng                               |
| R4           | Handler                                  | Facility tồn tại, chưa xóa và `Status == Active`                                                       | `Favorite.FacilityUnavailable` (M5)         |
| R5           | Handler, Repository, DB                  | Dòng đang hiển thị → M3; unique index chặn request đồng thời                                           | `Favorite.AlreadyExists` (M3)               |
| R6           | Repository                               | UPDATE có điều kiện, 0 dòng → M4                                                                       | `Favorite.NotFound` (M4)                    |
| R7           | Handler                                  | Không đặt giới hạn số lượng                                                                            | Không áp dụng                               |
| R8           | Repository                               | Không lọc `Status` khi xem và khi bỏ thích; trả `isActive = false` cho cơ sở tạm ngưng                 | Không áp dụng                               |
| R9           | Repository                               | Global Query Filter loại Facility đã xóa khỏi danh sách; DELETE không thấy dòng → M4                   | `Favorite.NotFound` (M4)                    |
| R10          | Repository                               | Restore ghi đè `CreatedAt`; sắp xếp `CreatedAt DESC, FacilityId ASC`                                   | Không áp dụng                               |
| R11          | Endpoint (`PageQuery`), Repository       | `pageSize` mặc định 10, tối đa 100 (cắt, không báo lỗi). Đếm và lấy dữ liệu cùng bộ lọc                | Không áp dụng                               |

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL                                     | Quyền                                                    | Mục đích                | AC                                              |
| ------ | --------------------------------------- | -------------------------------------------------------- | ----------------------- | ----------------------------------------------- |
| POST   | `/api/v1/favorites/{facilityId}`        | `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` | Thêm cơ sở yêu thích    | AC-01, AC-02, AC-03, AC-05, AC-06, AC-08, AC-11 |
| DELETE | `/api/v1/favorites/{facilityId}`        | `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` | Bỏ yêu thích một cơ sở  | AC-02, AC-03, AC-04, AC-07, AC-09, AC-10, AC-11 |
| GET    | `/api/v1/favorites?page=1&pageSize=10`  | `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` | Xem danh sách của mình  | AC-01, AC-02, AC-03, AC-04, AC-08 đến AC-13     |

Quy ước chung:

- Thành công có dữ liệu: **200** trả thẳng object. Không dữ liệu: **204**. POST trả 204 (mục 2.3).
- Danh sách: `?page=&pageSize=`, trả `PagedResult<T>`.
- Lỗi: `ProblemDetails` có `code`, `traceId`; lỗi validate thêm `errors[]` (mẫu ở `docs/templates/README.md` mục 5).
- JSON camelCase. Thời điểm ISO 8601 có offset. 
- Đăng nhập bằng cookie HttpOnly; request ghi phải có `Origin` thuộc `Cors:AllowedOrigins`.
- `facilityId` là `Guid` (cột `uuid`).

### 6.2 Chi tiết từng API

#### POST /api/v1/favorites/{facilityId}

**Mục đích:** Thêm một cơ sở đang hoạt động vào danh sách yêu thích. **AC:** AC-01, AC-02, AC-03, AC-05, AC-06, AC-08, AC-11. **Quy tắc:** R1–R5, R7, R10.

**Quyền:** `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` ở Route Group. Permission `favorite_facility.manage` gán cho role Customer.

**Request**

| Vị trí | Trường       | Kiểu | Bắt buộc | Mô tả                      |
| ------ | ------------ | ---- | -------- | -------------------------- |
| path   | `facilityId` | Guid | Có       | ID cơ sở muốn thêm yêu thích |

Không có body.

**Validation**

| Bước              | Điều kiện lỗi                       | Kết quả                                                                                                   |
| ----------------- | ----------------------------------- | --------------------------------------------------------------------------------------------------------- |
| Parameter Binding | `facilityId` sai định dạng Guid     | 400 `Common.BadRequest`, trước khi gửi command                                                            |
| FluentValidation  | `facilityId` là `Guid.Empty`        | 422 `Validation.Failed`, `errors[].field = facilityId`, `errors[].code = Favorite.FacilityIdRequired`     |

**Xử lý**

1. Endpoint tạo `AddFavoriteFacilityCommand(facilityId)`, gửi qua `ISender`. Pipeline validate, rồi `TransactionBehavior` mở transaction.
2. Handler lấy `UserId` từ `ICurrentUser`.
3. Đọc Facility theo `facilityId` (global filter loại cơ sở đã xóa). Không có → `Favorite.FacilityUnavailable` (M5).
4. Tìm Favorite theo (`UserId`, `facilityId`) **kể cả đã xóa** (repository dùng `IgnoreQueryFilters()`).
5. Có dòng và `IsDeleted = false` → `Favorite.AlreadyExists` (M3), kể cả khi cơ sở đang tạm ngưng.
6. Facility không phải `Active` → M5.
7. Không có dòng → thêm dòng mới (INSERT). Có dòng đã xóa → Restore: UPDATE có điều kiện `IsDeleted = true`, đặt `IsDeleted = false`, `CreatedAt` và `UpdatedAt` = `TimeProvider.GetUtcNow()`. 0 dòng bị ảnh hưởng (request khác vừa Restore) → M3.
8. `Result` thành công → Transaction behavior SaveChanges và commit. Vi phạm unique `ux_favorite_facilities_user_facility` → rollback, M3.
9. Endpoint gọi `ToResponse()` → 204. Gửi lại sau khi lần đầu đã commit: nhận M3, FE coi cơ sở đã được thích (US mục 9).

**Response 204:** không body.

**Lỗi**

| HTTP | `code`                        | Khi nào                                                           |
| ---- | ----------------------------- | ----------------------------------------------------------------- |
| 400  | `Common.BadRequest`           | `facilityId` không bind được Guid                                 |
| 401  | `Auth.Unauthorized`           | Chưa đăng nhập (M1)                                               |
| 403  | `Auth.Forbidden`              | Thiếu permission (M2)                                             |
| 403  | `Common.OriginNotAllowed`     | Request ghi bị từ chối Origin                                     |
| 404  | `Favorite.FacilityUnavailable`| Cơ sở không tồn tại, đã xóa hoặc không Active (M5)                |
| 409  | `Favorite.AlreadyExists`      | Cơ sở đã có trong danh sách (M3)                                  |
| 409  | `Common.ConcurrencyConflict`  | Deadlock hoặc serialization failure khi Restore (mục 9)           |
| 422  | `Validation.Failed`           | `Guid.Empty`                                                      |

Ví dụ lỗi M5:

```json
{
  "title": "Not Found",
  "status": 404,
  "detail": "Cơ sở không tồn tại hoặc không hoạt động.",
  "code": "Favorite.FacilityUnavailable",
  "traceId": "<id>"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant A as HTTP Pipeline
    participant E as FavoriteEndpoints
    participant P as MediatR Pipeline
    participant H as AddFavoriteFacilityHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL

    C->>A: POST /api/v1/favorites/{facilityId}
    A->>A: Cookie + permission favorite_facility.manage
    alt Chưa đăng nhập, thiếu quyền, Origin lạ hoặc binding sai
        A-->>C: 401 / 403 / 400 ProblemDetails
    else Hợp lệ
        A->>E: facilityId (Guid)
        E->>P: Send(AddFavoriteFacilityCommand)
        alt Guid.Empty
            P-->>C: 422 Validation.Failed (Favorite.FacilityIdRequired)
        else Command hợp lệ
            P->>DB: BEGIN
            P->>H: Handle
            H->>R: Đọc Facility
            R->>DB: SELECT facilities (chưa xóa)
            R-->>H: Facility hoặc null
            alt Không có Facility
                H-->>P: Failure M5
                P->>DB: ROLLBACK
                P-->>C: 404 Favorite.FacilityUnavailable
            else Có Facility
                H->>R: Tìm Favorite kể cả đã xóa
                R->>DB: SELECT theo UserId, FacilityId (IgnoreQueryFilters)
                R-->>H: Favorite hoặc null
                alt Favorite đang hiển thị
                    H-->>P: Failure M3
                    P->>DB: ROLLBACK
                    P-->>C: 409 Favorite.AlreadyExists
                else Facility không Active
                    H-->>P: Failure M5
                    P->>DB: ROLLBACK
                    P-->>C: 404 Favorite.FacilityUnavailable
                else Chưa có dòng
                    H->>R: Add (INSERT)
                    H-->>P: Success
                else Dòng đã xóa
                    H->>R: Restore có điều kiện IsDeleted = true
                    R->>DB: UPDATE is_deleted, created_at, updated_at
                    DB-->>R: Số dòng
                    R-->>H: 0 hoặc 1
                    H-->>P: 1 dòng: Success, 0 dòng: Failure M3
                end
                opt Success
                    P->>DB: SaveChanges
                    alt Vi phạm unique
                        P->>DB: ROLLBACK
                        P-->>C: 409 Favorite.AlreadyExists
                    else Lưu được
                        P->>DB: COMMIT
                        P-->>C: 204 No Content
                    end
                end
            end
        end
    end
```

#### DELETE /api/v1/favorites/{facilityId}

**Mục đích:** Bỏ một cơ sở khỏi danh sách yêu thích của khách, kể cả cơ sở đang tạm ngưng. **AC:** AC-02, AC-03, AC-04, AC-07, AC-09, AC-10, AC-11. **Quy tắc:** R1–R3, R6, R8–R10.

**Quyền:** `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` ở Route Group.

**Request**

| Vị trí | Trường       | Kiểu | Bắt buộc | Mô tả                      |
| ------ | ------------ | ---- | -------- | -------------------------- |
| path   | `facilityId` | Guid | Có       | ID cơ sở cần bỏ yêu thích  |

Không có body.

**Validation**

| Bước              | Điều kiện lỗi                    | Kết quả                                                                                               |
| ----------------- | -------------------------------- | ----------------------------------------------------------------------------------------------------- |
| Parameter Binding | `facilityId` sai định dạng Guid  | 400 `Common.BadRequest`, trước khi gửi command                                                        |
| FluentValidation  | `facilityId` là `Guid.Empty`     | 422 `Validation.Failed`, `errors[].field = facilityId`, `errors[].code = Favorite.FacilityIdRequired` |

**Xử lý**

1. Endpoint gửi `RemoveFavoriteFacilityCommand` qua `ISender`. Sau validate, `TransactionBehavior` mở transaction.
2. Handler lấy `UserId` từ `ICurrentUser`. Repository chạy một UPDATE có điều kiện: `UserId`, `FacilityId`, `IsDeleted = false` và Facility chưa xóa. Không giới hạn `Status` của Facility.
3. UPDATE đặt `IsDeleted = true`, `UpdatedAt` = giờ UTC hiện tại, giữ nguyên `CreatedAt`. 0 dòng → `Favorite.NotFound` (M4). 1 dòng → `Result.Success()`.
4. Behavior commit khi thành công, rollback khi thất bại. Endpoint gọi `ToResponse()`.

**Response 204:** không body.

**Lỗi**

| HTTP | `code`                       | Khi nào                                                              |
| ---- | ---------------------------- | -------------------------------------------------------------------- |
| 400  | `Common.BadRequest`          | Path không bind được Guid                                            |
| 401  | `Auth.Unauthorized`          | Chưa đăng nhập (M1)                                                  |
| 403  | `Auth.Forbidden`             | Thiếu permission (M2)                                                |
| 403  | `Common.OriginNotAllowed`    | Request ghi bị từ chối Origin                                        |
| 404  | `Favorite.NotFound`          | Cơ sở không có trong danh sách của mình, kể cả khi cơ sở đã xóa (M4) |
| 409  | `Common.ConcurrencyConflict` | Xung đột DB, dịch theo mục 9                                         |
| 422  | `Validation.Failed`          | `Guid.Empty`                                                         |

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant A as HTTP Pipeline
    participant E as FavoriteEndpoints
    participant P as MediatR Pipeline
    participant H as RemoveFavoriteFacilityHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL

    C->>A: DELETE /api/v1/favorites/{facilityId}
    alt Bị từ chối hoặc binding sai
        A-->>C: 401, 403 hoặc 400 ProblemDetails
    else Hợp lệ
        A->>E: facilityId (Guid)
        E->>P: Send(RemoveFavoriteFacilityCommand)
        alt Guid.Empty
            P-->>C: 422 Validation.Failed
        else Command hợp lệ
            P->>DB: BEGIN
            P->>H: Handle
            H->>R: Soft Delete theo UserId, facilityId
            R->>DB: UPDATE có điều kiện
            DB-->>R: Số dòng
            R-->>H: Kết quả
            alt 0 dòng
                H-->>P: Failure M4
                P->>DB: ROLLBACK
                P-->>C: 404 Favorite.NotFound
            else 1 dòng
                H-->>P: Success
                P->>DB: SaveChanges + COMMIT
                P-->>C: 204 No Content
            end
        end
    end
```

#### GET /api/v1/favorites

**Mục đích:** Xem danh sách yêu thích của chính mình, lần thích gần nhất đứng đầu. **AC:** AC-01–AC-04, AC-08–AC-13. **Quy tắc:** R1–R3, R8–R11.

**Quyền:** `.RequirePermission(PermissionCodes.FavoriteFacilityManage)` ở Route Group, cùng DELETE.

**Request**

| Vị trí | Trường     | Kiểu | Bắt buộc | Mô tả                             |
| ------ | ---------- | ---- | -------- | --------------------------------- |
| Query  | `page`     | int  | Không    | Trang bắt đầu từ 1, mặc định 1    |
| Query  | `pageSize` | int  | Không    | Mặc định 10, tối đa 100           |

**Validation:** dùng `[AsParameters] PageQuery`. Sai kiểu hoặc tràn `int` → 400 `Common.BadRequest` ở bước binding. `ToPagination()` chuẩn hóa: `page < 1` thành 1, `pageSize < 1` thành 10, `pageSize > 100` thành 100. Không cần FluentValidation riêng.

**Xử lý**

1. Endpoint gửi `ListFavoriteFacilityQuery` với `PaginationRequest`. Handler lấy `UserId` từ `ICurrentUser`. Không cache, không mở transaction.
2. Repository đọc `AsNoTracking()`: Favorite của `UserId` chưa xóa, join Facility chưa xóa. Giữ cơ sở tạm ngưng. `TotalCount` và `Items` dùng cùng bộ lọc.
3. `OrderBy CreatedAt DESC, FacilityId ASC` rồi `Skip/Take`. Mỗi mục: `facilityId`, `name`, `address` (ghép `AddressLine`, `District`, `Province`), `coverImageUrl` (ảnh chưa xóa có `IsCover = true`, không có thì `null`), `isActive` (`Status == Active`).

**Response 200:** `PagedResult<FavoriteFacilityResponse>`. Chưa thích cơ sở nào: `items: []`, `totalCount: 0`, `totalPages: 0`. Trang vượt phạm vi: `items: []`, metadata vẫn tính theo tổng.

```json
{
  "items": [
    {
      "facilityId": "38d350e2-d277-4737-9558-1f6742aeec68",
      "name": "Sân Cầu Lông Quận 7",
      "address": "12 Nguyễn Văn Linh, Quận 7, TP.HCM",
      "coverImageUrl": null,
      "isActive": false
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

**Lỗi**

| HTTP | `code`              | Khi nào                         |
| ---- | ------------------- | ------------------------------- |
| 400  | `Common.BadRequest` | Query không bind được kiểu `int` |
| 401  | `Auth.Unauthorized` | Chưa đăng nhập (M1)             |
| 403  | `Auth.Forbidden`    | Thiếu permission (M2)           |

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant A as HTTP Pipeline
    participant E as FavoriteEndpoints
    participant P as MediatR Pipeline
    participant H as ListFavoriteFacilityHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL

    C->>A: GET /api/v1/favorites?page=1&pageSize=10
    alt Bị từ chối hoặc binding sai
        A-->>C: 401, 403 hoặc 400 ProblemDetails
    else Hợp lệ
        A->>E: PageQuery
        E->>P: Send(ListFavoriteFacilityQuery)
        P->>H: Handle
        H->>R: Lấy trang theo UserId từ ICurrentUser
        R->>DB: COUNT theo bộ lọc chính chủ
        DB-->>R: TotalCount
        R->>DB: SELECT cùng bộ lọc, ORDER BY, OFFSET, LIMIT
        DB-->>R: Items
        R-->>H: Items và TotalCount
        H-->>E: PagedResult
        E-->>C: 200 OK (kể cả trang rỗng)
    end
```

## 7. Activity Diagram

```mermaid
flowchart TD
    A[Request Favorite] --> B{Đã đăng nhập?}
    B -->|Không| M1[401 - M1]
    B -->|Có| C{Có permission favorite_facility.manage?}
    C -->|Không| M2[403 - M2]
    C -->|Có| D{Thao tác}

    D -->|Thêm| E{Facility tồn tại, chưa xóa?}
    E -->|Không| M5[404 - M5]
    E -->|Có| F{Favorite đang hiển thị?}
    F -->|Có| M3[409 - M3]
    F -->|Không| G{Facility Active?}
    G -->|Không| M5
    G -->|Có| H{Đã có dòng đã xóa?}
    H -->|Không| I[INSERT dòng mới]
    H -->|Có| RS[Restore, ghi đè CreatedAt]

    I --> U{Vi phạm unique?}
    U -->|Có| M3
    U -->|Không| CM[Commit]
    RS --> RC{Restore được 1 dòng?}
    RC -->|Không| M3
    RC -->|Có| CM

    D -->|Bỏ| J[Soft Delete nguyên tử theo chính chủ]
    J --> K{Ảnh hưởng 1 dòng?}
    K -->|Không| M4[404 - M4]
    K -->|Có| CM

    CM --> S[204 No Content]

    D -->|Xem| L[Lọc chính chủ, loại cơ sở đã xóa, giữ cơ sở tạm ngưng]
    L --> N[Count cùng điều kiện]
    N --> O[OrderBy, Skip, Take]
    O --> Q[200 PagedResult]
```

## 8. Error Codes

| Code                            | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`)      | Tiếng Anh (`ErrorMessages.resx`)               | Thông báo US    | API                 |
| ------------------------------- | ---- | ----------------------------------------- | ---------------------------------------------- | --------------- | ------------------- |
| `Auth.Unauthorized`             | 401  | Bạn chưa đăng nhập.                       | You are not signed in.                         | M1              | POST, DELETE, GET   |
| `Auth.Forbidden`                | 403  | Bạn không có quyền thực hiện thao tác này.| You do not have permission to do this.         | M2              | POST, DELETE, GET   |
| `Favorite.AlreadyExists`        | 409  | Cơ sở đã có trong danh sách yêu thích.    | This facility is already in your favorites.    | M3              | POST                |
| `Favorite.NotFound`             | 404  | Cơ sở không có trong danh sách yêu thích. | This facility is not in your favorites.        | M4              | DELETE              |
| `Favorite.FacilityUnavailable`  | 404  | Cơ sở không tồn tại hoặc không hoạt động. | This facility does not exist or is not active. | M5              | POST                |
| `Favorite.FacilityIdRequired`   | 422  | Mã cơ sở không hợp lệ.                    | Facility id is required.                       | (lỗi validate)  | POST, DELETE        |

- **M1, M2** dùng mã và câu chung của hệ thống. Nghĩa tương đương câu trong US nên giữ nguyên (mục 2.3).
- **4 mã mới** (`Favorite.AlreadyExists`, `Favorite.NotFound`, `Favorite.FacilityUnavailable`, `Favorite.FacilityIdRequired`): thêm câu vào **cả** `ErrorMessages.resx` và `ErrorMessages.vi.resx`, thêm vào `AllCodes()` trong `ErrorMessagesTests`.

## 9. Concurrency & Transaction

- Command đi qua Logging → Validation → ConstraintViolation → Transaction → Handler. `TransactionBehavior` mở transaction trước handler, SaveChanges và commit khi `Result.Success`, rollback khi `Result.Failure` hoặc exception. Repository dùng cùng `AppDbContext` với `EfUnitOfWork`. Handler không gọi SaveChanges.
- INSERT: `AuditableEntityInterceptor` gán `CreatedAt` khi SaveChanges. Restore và Soft Delete dùng `ExecuteUpdateAsync` (mẫu `RefreshTokenRepository`), không đi qua interceptor nên ghi `UpdatedAt` (và `CreatedAt` khi Restore) tường minh từ `TimeProvider`. DELETE giữ `CreatedAt`.
- Truy vấn Restore dùng `IgnoreQueryFilters()` vì global filter đang ẩn dòng đã xóa.
- UPDATE chạy ngay trong repository: dịch deadlock hoặc serialization failure qua `PostgresErrorTranslator.IsConcurrencyConflict` thành `ConcurrencyConflictException` → 409 `Common.ConcurrencyConflict`. UPDATE 0 dòng xử lý theo nghiệp vụ (bảng dưới).
- Không khóa dòng Facility (mục 2.3).

| Tình huống                              | Điều gì chặn                                                                          | Người dùng thấy                                                   |
| --------------------------------------- | ------------------------------------------------------------------------------------- | ----------------------------------------------------------------- |
| Hai POST cùng cặp, chưa có dòng         | Unique index `ux_favorite_facilities_user_facility`, đăng ký trong `ConstraintErrorMap` | Một 204, một 409 M3, còn một dòng vật lý                          |
| Hai POST Restore cùng dòng đã bỏ        | UPDATE theo cặp, điều kiện `IsDeleted = true`                                         | Một 204, một 409 M3, giữ nguyên ID                                |
| Hai DELETE cùng lượt thích              | UPDATE theo cặp, điều kiện `IsDeleted = false`                                        | Một 204, một 404 M4, dòng giữ trạng thái đã xóa                   |
| Gửi lại POST sau khi lần đầu đã commit  | Handler thấy dòng đang hiển thị                                                       | 409 M3 (kể cả cơ sở đã tạm ngưng). FE coi cơ sở đã được thích     |
| Facility bị xóa rồi khách DELETE        | Join Facility chưa xóa trong chính câu UPDATE                                         | 404 M4                                                            |
| GET lúc dữ liệu đang đổi                | `COUNT` và `SELECT` là hai câu đọc                                                    | Có thể lệch snapshot nếu có ghi commit giữa hai câu               |

## 10. Test Plan

Gắn `[Trait("Spec", "TDD-FAVORITE-001/T01")]` theo ID. Integration dùng `AuthApiFactory` và PostgreSQL Testcontainers, cookie và Origin hợp lệ. Ca đồng thời dùng request và transaction riêng.

| ID  | AC / R / Code                                 | Loại               | Given                                                                     | When                                                                                | Then                                                                                                                                       |
| --- | --------------------------------------------- | ------------------ | ------------------------------------------------------------------------- | ----------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| T01 | AC-01, R3                                     | Integration        | Customer, cơ sở Active có 6 sân và ảnh bìa                                | POST rồi GET                                                                        | 204 rồi 200, đúng 1 mục có `facilityId`, `name`, `address`, `coverImageUrl`, `isActive = true`                                             |
| T02 | AC-02, R1, M1                                 | Integration        | Chưa đăng nhập                                                            | Gọi cả 3 API                                                                        | Cả 3 trả 401 `Auth.Unauthorized`                                                                                                           |
| T03 | AC-03, R1, M2                                 | Integration        | Tài khoản chỉ có role Admin; tài khoản Owner + Customer; tài khoản Staff + Customer | Mỗi tài khoản thử POST, GET, DELETE                                         | Admin: 403 `Auth.Forbidden` cả 3. Owner + Customer và Staff + Customer: 204, 200, 204                                                      |
| T04 | AC-04, AC-13, R2                              | Integration        | An có 3 mục, Bình chưa thích cơ sở nào                                    | Bình GET rồi DELETE một cơ sở của An                                                | GET 200 `items: []`, `totalCount: 0`; DELETE 404 `Favorite.NotFound`; danh sách của An vẫn 3 mục                                           |
| T05 | AC-05, R4, M5                                 | Integration        | 6 ID: cơ sở Draft, PendingApproval, Rejected, Inactive (chưa thích), đã xóa, ID không tồn tại | POST từng ID                                                     | Cả 6 trả 404 `Favorite.FacilityUnavailable`, không thêm dòng nào                                                                           |
| T06 | AC-06, R5, M3                                 | Integration        | Customer đã POST thành công 1 cơ sở Active                                | POST lại, rồi GET                                                                   | POST lại 409 `Favorite.AlreadyExists`; GET có đúng 1 mục. Bao phủ cả gửi lại do mất mạng                                                   |
| T07 | AC-07, R6, M4                                 | Integration        | Có 1 lượt thích đang hiển thị                                             | DELETE, GET, DELETE lần nữa                                                         | Lần 1 204, tổng giảm 1, dòng giữ ID, `IsDeleted = true`, `UpdatedAt` mới; lần 2 404 `Favorite.NotFound`                                    |
| T08 | AC-08, R7                                     | Integration        | 101 cơ sở Active                                                          | POST lần lượt 101 cơ sở, rồi GET                                                    | 101 lần 204; GET `totalCount = 101`                                                                                                        |
| T09 | AC-09, R8, M3, M5                             | Integration        | 1 cơ sở đã thích, sau đó chuyển Inactive                                  | GET; POST lại; DELETE; POST lần nữa                                                 | GET vẫn có mục với `isActive = false`; POST 409 `Favorite.AlreadyExists`; DELETE 204; POST 404 `Favorite.FacilityUnavailable`              |
| T10 | AC-10, R9, M4                                 | Integration        | Khách thích 3 cơ sở, 1 cơ sở bị xóa                                       | GET; DELETE cơ sở đã xóa                                                            | GET `items` 2 mục, `totalCount = 2`; DELETE 404 `Favorite.NotFound`                                                                        |
| T11 | AC-11, R10                                    | Integration        | Thích A rồi B (cách nhau ít nhất 1 giây)                                  | Bỏ A, thích lại A, GET                                                              | Thứ tự A rồi B, A giữ ID cũ, `totalCount = 2`, `CreatedAt` của A mới hơn B                                                                 |
| T12 | AC-12, R11                                    | Integration        | Khách A có 25 mục; khách B có 101 mục                                     | A: GET mặc định và `page=3`. B: GET `pageSize=200`                                  | A: trang 1 có 10, trang 3 có 5, `totalCount = 25`. B: trang 1 có 100 mục, `pageSize = 100`                                                  |
| T13 | R10, R11, `Common.BadRequest`                 | Integration        | 3 mục có cùng `CreatedAt` (chèn trực tiếp), khách thích 3 cơ sở           | GET `page=0&pageSize=0`; GET `pageSize=500`; GET `page=abc`; GET `page=99`          | Thứ tự theo `FacilityId` tăng dần; `page=1,pageSize=10`; `pageSize=100`; 400 `Common.BadRequest`; `items: []` và `totalCount = 3`          |
| T14 | `Favorite.FacilityIdRequired`                 | Unit + Integration | Customer                                                                  | Validator với `Guid.Empty`; POST và DELETE với `facilityId = abc`                   | Validator có lỗi `Favorite.FacilityIdRequired`; `abc` trả 400 `Common.BadRequest`; `Guid.Empty` trả 422 `errors[0].code = Favorite.FacilityIdRequired` |
| T15 | R5, R6, M3, M4                                | Integration        | 3 case: chưa có dòng; dòng đã xóa; dòng đang thích                        | Case 1, 2: 2 POST đồng thời. Case 3: 2 DELETE đồng thời                             | Case 1, 2: một 204 và một 409 `Favorite.AlreadyExists`. Case 3: một 204 và một 404 `Favorite.NotFound`. Luôn đúng 1 dòng vật lý           |
| T16 | R1, M2, US mục 9                              | Integration        | Customer đã gọi API (cache quyền `permissions:{userId}` đã có)            | Khóa tài khoản trong DB, xóa key cache quyền qua `ICacheService`, gọi cả 3 API       | Cả 3 trả 403 `Auth.Forbidden`. (Không xóa cache thì tối đa 1 phút mới có hiệu lực, theo US)                                                |
| T17 | R1, `Common.OriginNotAllowed`                 | Integration        | Cookie hợp lệ, Origin lạ                                                  | DELETE một cơ sở đang thích                                                         | 403 `Common.OriginNotAllowed`; lượt thích giữ nguyên                                                                                       |
| T18 | R2, R4–R6                                     | Unit               | Repository giả trả lần lượt: Facility null; dòng đang hiển thị; Restore 0 dòng; Remove 0 dòng | Gọi handler tương ứng                                                | `Favorite.FacilityUnavailable`; `Favorite.AlreadyExists`; `Favorite.AlreadyExists`; `Favorite.NotFound`. Mọi lời gọi repository truyền đúng `UserId` |
| T19 | R6, `Common.ConcurrencyConflict`              | Integration        | Thay `IFavoriteFacilityRepository` bằng bản giả chạy UPDATE thật rồi ném `ConcurrencyConflictException` | DELETE một cơ sở đang thích                                           | 409 `Common.ConcurrencyConflict`; sau đó dòng vẫn `IsDeleted = false`, `UpdatedAt` không đổi (rollback)                                    |
| T20 | Permission mới                                | Integration        | Seeder đã chạy                                                            | Đọc quyền của role Customer, Owner, Staff, Admin                                    | Chỉ role Customer có `favorite_facility.manage`                                                                                            |

Test hiện có làm căn cứ: `PipelineOrderTests`, `TransactionBehaviorTests`, `ConstraintViolationBehaviorTests`, `RepositoryTests`, `UnitOfWorkTests`, `DeadlockTranslationTests`, `PaginationTests`, `ErrorMessagesTests`, `PlatformConfigApiTests`, `GlobalExceptionHandlerTests`, `SecurityTests`.

## 11. External API

Không áp dụng. URL ảnh bìa lấy từ dữ liệu `FacilityImage` có sẵn.

## 12. Rủi ro & câu hỏi

Không còn câu hỏi mở. Các câu đã chốt (leader, 2026-12-21):

| #   | Câu hỏi                                                                    | Quyết định                                                                                     |
| --- | -------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------- |
| Q1  | Đồng bộ mã lỗi, AC, luồng Restore giữa các mục                             | Đã đồng bộ theo mục 8                                                                          |
| Q2  | Câu M1, M2 khác câu chung của hệ thống                                     | Dùng câu chung, không sửa US                                                                   |
| Q3  | Tên field danh sách                                                        | `facilityId`, `name`, `address`, `coverImageUrl`, `isActive`                                   |
| Q4  | Restore có ghi đè `CreatedAt` không                                        | Có, ghi đè; không thêm cột                                                                     |
| Q5  | Cơ sở đã thích chuyển tạm ngưng rồi POST lại: M3 hay M5                    | M3                                                                                             |
| Q6  | Có khóa dòng Facility khi thêm, bỏ thích không                             | Không khóa                                                                                     |
| Q7  | Cơ sở quay về nháp, chờ duyệt, bị từ chối                                  | Không xảy ra: luồng cơ sở không đi lùi                                                         |
| Q8  | Quyền mới `favorite_facility.manage`                                       | Thêm, chỉ gán role Customer                                                                    |

Rủi ro còn lại: nếu sau này luồng cơ sở cho đi lùi (Active → chờ duyệt, nháp), phải sửa lại danh sách và quy tắc R4.

## 13. References

- US và template: `docs/stories/US-FAVORITE-001-co-so-yeu-thich.md`, `docs/templates/tdd.md`, `docs/templates/README.md`.
- Quy ước: `AGENTS.md`, `CONTRIBUTING.md`. ADR-002, ADR-005, ADR-006, ADR-008, ADR-009 ở `docs/decisions/`.
- Database: `docs/database/overview.md`, `FavoriteFacilityConfiguration.cs`, `BaseEntityConfiguration.cs`, `FacilityImageConfiguration.cs`.
- API mẫu: `PlatformEndpoints.cs`, `ApiEndpoint.cs`, `PageQuery.cs`, `Pagination.cs`, `Auth.cs`, `ErrorHandling.cs`.
- Transaction và ghi có điều kiện: `TransactionBehavior.cs`, `ConstraintViolationBehavior.cs`, `EfUnitOfWork.cs`, `AuditableEntityInterceptor.cs`, `RefreshTokenRepository.cs`.
- Quyền: `PermissionService.cs` (cache 1 phút), `PermissionRepository.cs`, `ReferenceDataSeeder.cs`.

## Change Log

| Version | Ngày       | Ai          | Thay đổi                                                                                                           |
| ------- | ---------- | ----------- | ------------------------------------------------------------------------------------------------------------------ |
| 1       | 2026-12-17 | Codex       | Bản nháp đầu: DELETE, GET, mục 8–13                                                                                |
| 2       | 2026-12-21 | white230906 | Sửa theo review vòng 1 và quyết định Q1–Q8. Đồng bộ mã lỗi, AC, luồng POST (Restore, thứ tự M3 trước M5), đổi tên file Errors/Dtos, bổ sung T09, T13, T16, T19, T20. Thêm phụ lục nhận xét |

---

## Phụ lục: Nhận xét bản TDD cũ (dành cho member)

Bản v1 có nền tốt: DELETE và GET viết kỹ, sequence diagram có nhánh lỗi, mục 9 (đồng thời) bám sát thực tế, Test Plan phủ đủ AC. Bản đầu tiên bị trả vì các lỗi sau. Lần sau tự soát trước khi mở PR.

### A. Phải sửa trước khi nộp (Blocker)

| # | Lỗi ở bản cũ | Cách làm đúng |
| --- | --- | --- |
| 1 | Còn 7 câu đánh dấu chờ xác nhận trong mục 12, trong đó Q1 là việc của người viết (đồng bộ các mục với nhau) | Chỉ để lại câu cần **leader** quyết, kèm gợi ý trả lời. Việc đồng bộ tài liệu thì tự làm xong. Câu nghiệp vụ hay đánh đổi thiết kế (Q2–Q7) hỏi leader sớm, không đợi tới lúc nộp |
| 2 | Front matter còn chữ mẫu `<github username>`, `<yyyy-mm-dd>`; Change Log ghi người "Codex" | Điền đúng GitHub username, ngày thật. Người chịu trách nhiệm phải là người, không phải tên công cụ |
| 3 | Cột AC ở mục 6.1 viết `AC-01-06-08-11`, không ai biết là danh sách hay khoảng, và thiếu AC-03, 05, 10, 12 | Viết từng AC cách nhau dấu phẩy. Mục 6.1, mục 6.2 và Test Plan phải khớp nhau |

### B. Phải sửa (Major)

| # | Lỗi ở bản cũ | Cách làm đúng |
| --- | --- | --- |
| 4 | Mã lỗi mỗi nơi một kiểu: `AlreadyExits` / `AlreadyExists`; M5 lúc `NotFound` lúc `FacilityUnavailable`; `FacilityIsRequired` / `FacilityIdRequired`; mục 8 thiếu một mã | Chọn **một** bộ mã ở mục 8 rồi tìm và thay ở mọi nơi (mục 5, 6.2, ví dụ JSON, Test Plan). Mã mới nào cũng phải có câu vi + en trong mục 8 |
| 5 | POST ghi GUID sai định dạng trả 422, trong khi code thật trả 400 `Common.BadRequest` (DELETE ở cùng file lại ghi đúng) | Đối chiếu `ErrorHandling.cs` rồi viết **giống nhau** cho các API cùng loại. Thiếu cả dòng 403 `Common.OriginNotAllowed` cho request ghi |
| 6 | Tên file `FavoriteFacilityErrors.cs`, `FavoriteFacilityDtos.cs` | Theo quy ước `<Cụm>Errors.cs`, `<Cụm>Dtos.cs` → `FavoriteErrors.cs`, `FavoriteDtos.cs` (`CONTRIBUTING.md` mục 2). Use case không cần validator thì ghi "Query + Handler", đừng ghi cho đủ bộ |
| 7 | Mục 3.2 ghi "handler kiểm vai trò và trạng thái tài khoản" | Trái ADR-009: kiểm quyền bằng permission ở endpoint, không suy từ role trong handler. Ghi đúng chỗ nào bảo đảm (authorization, `PermissionRepository` loại tài khoản bị khóa, cache 1 phút) |
| 8 | Test Plan có dòng không kiểm được: "POST trả M5" (không status, không code), "giá trị số được chuẩn hóa" (không nói giá trị nào), T16 dựa vào câu hỏi còn mở | Mỗi dòng **Then** phải có status + `code` + con số cụ thể, ví dụ `page=0&pageSize=0` → `page=1, pageSize=10`. Test lỗi phải nói cách gây ra lỗi |
| 9 | Heading POST viết `` #### `POST /api/v1/favorites `` (thừa backtick, thiếu `{facilityId}`) | Heading đúng `#### POST /api/v1/favorites/{facilityId}`. `scripts/check-docs.sh` chỉ nhận dạng này: heading sai thì CI **vẫn xanh nhưng không kiểm POST** |

### C. Nên sửa (Minor)

| # | Lỗi ở bản cũ | Cách làm đúng |
| --- | --- | --- |
| 10 | Mục "Xử lý" của POST không có bước Restore, nhưng sequence và activity có | Ba nơi (Xử lý, sequence, activity) phải kể **cùng một luồng**. Viết xong thì đọc lại từng bước so với sơ đồ. Vì index unique không partial, thiếu Restore là lỗi logic thật |
| 11 | Cột Quyền ở 6.1 chép nguyên hai lựa chọn của template và tên hằng không tồn tại | Ghi **một** giá trị: `.RequirePermission(PermissionCodes.FavoriteFacilityManage)`. URL sai chính tả (`facilitiyId`), thiếu `/` đầu |
| 12 | R4 ở mục 5 ghi "chưa bị xcaoss", thiếu điều kiện chính `Status == Active` | Mỗi quy tắc ghi đủ điều kiện, đọc lại một lần |
| 13 | Tìm dòng đã xóa nhưng không nói phải bỏ global filter | Truy vấn "kể cả đã xóa" phải ghi rõ `IgnoreQueryFilters()`, nếu không code theo sẽ INSERT trùng và vi phạm unique |
| 14 | Ghi "cần kiểm tra kiểu khóa thật" ngay trong TDD | Kiểm xong rồi ghi kết luận (`Guid`, cột `uuid`). TDD không phải sổ ghi chú việc chưa làm |
| 15 | "Tạo mới: theo quyết định ở mục 2.3" nhưng mục 2.3 không có quyết định đó | Câu nào trỏ sang mục khác thì mục đó phải có nội dung |

### D. Nit

Nhiều lỗi chính tả ("FAVARITE", "thực hiệnsss", "tryền", "Xử lsy", "Sữa", "Repositoty", "JWT Beaver"...). Bật kiểm chính tả hoặc đọc lại một lượt trước khi nộp. Tiêu đề viết tiếng Việt: "Cơ sở yêu thích".

### E. Danh sách tự kiểm trước khi mở PR

1. Chạy `bash scripts/check-docs.sh`, phải thoát 0. Heading API đúng dạng để script nhận.
2. Mục 12 không còn dòng chờ xác nhận, trừ câu thật sự cần leader quyết (kèm gợi ý trả lời).
3. Tìm từng mã lỗi (`Favorite.`) và từng `AC-` trong cả file: ghi giống nhau ở mọi nơi.
4. Mỗi API có đủ 8 phần và sequence khớp mục "Xử lý".
5. Chạy `/rh-self-check tdd` hoặc đối chiếu `docs/checklists/review-tdd.md`, mỗi "Đạt" có bằng chứng.
6. Điều gì US chưa nói rõ thì **dừng và hỏi**, không tự quyết trong TDD.
