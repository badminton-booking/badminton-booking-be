---
id: TDD-FAVORITE-001
story: US-FAVORITE-001
status: draft
author: <github username>
reviewer: <github username>
version: 1
updated: 2026-12-15
---

# TDD-FAVORITE-001: Cơ sở yêu thích

## 1. Context & Goals

### 1.1 Problem

- Business Problem
Theo US-FAVORITE-001, vấn đề mà khách hàng đang gặp phải là nếu hôm nay tìm được một cơ sở ưng ý trên app nhưng đến hôm sau muốn quay lại cơ sở đó thì lại phải hì hục kiếm lại tên cơ sở, có thể dễ quên và chưa được thuận tiện lắm. Cho nên khách hàng muốn lưu lại những cơ sở quan tâm để thuận tiện tìm kiếm và đặt sân trong những lần tiếp theo.

Các tính năng cần hỗ trợ thêm đó là: thêm, bỏ và xem được danh sách cơ sở yêu thích của khách hàng.
- Current State (AS-IS)
Hiện trạng Implementation:
    - Ở tầng dữ liệu, đã có entity `FavoriteFacility` và migration định nghĩa bảng `favorite_facilities` để lưu liên kết giữa tài khoản và cơ sở.
    - Ở tầng chức năng: chưa có UseCase hay endpoint phục vụ cho chức năng thêm, bỏ và xem danh sách yêu thích

- Gap
Khách hàng hiện tại chưa thể đánh dấu một cơ sở là yêu thích, bỏ đánh dấu hoặc mở lại danh sách yêu thích của mình

### 1.2 Goals

- Khách hàng đã xác thực có thể đánh dấu một cơ sở đang hoạt động là yêu thích.
- Khách hàng có thể bỏ đánh dấu một cơ sở trong danh sách yêu thích của mình.
- Khách hàng có thể xem danh sách cơ sở yêu thích của mình theo lần thích gần nhất và có phân trang.

### 1.3 Non-goals

- Gửi thông báo, gợi ý các cơ sở khác và thống kê lượt thích.
- Hiển thị trạng thái đã yêu thích hay chưa trên màn hình xem chi tiết một cơ sở (thuộc US xem cơ sở)
- Việc chuyển cơ sở đang hoạt động về nháp, chờ duyệt hoặc bị từ chối thuộc US cơ sở.

## 2. Architecture

### 2.1 File tạo mới / sửa

Đường dẫn tính từ `be_rallyhubv2/`. Các tên ở dòng **Tạo** là tên đề xuất trong bản draft.

| Project           | File                                                                                                                                | Tạo / Sửa | Nội dung                                                                                                                                        |
| ----------------- | ----------------------------------------------------------------------------------------------------------------------------------- | --------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| application       | `be_rallyhubv2.application/features/favorite/FavoriteFacilityDtos.cs`                                                               | Tạo       | Định nghĩa dữ liệu trả về của một cơ sở yêu thích. Hai API ghi nhận `facilityId` từ path nên không cần body DTO.                                |
| application       | `be_rallyhubv2.application/features/favorite/FavoriteFacilityErrors.cs`                                                             | Tạo       | Định nghĩa ba lỗi nghiệp vụ M3–M5 theo mục 8.                                                                                                   |
| application       | `be_rallyhubv2.application/features/favorite/AddFavoriteFacility.cs`                                                                | Tạo       | Chứa command và handler kiểm tra cơ sở, thêm mới hoặc khôi phục lượt yêu thích của khách hiện tại.                                              |
| application       | `be_rallyhubv2.application/features/favorite/RemoveFavoriteFacility.cs`                                                             | Tạo       | Chứa command và handler bỏ yêu thích, trả M4 khi không còn mục có thể bỏ.                                                                       |
| application       | `be_rallyhubv2.application/features/favorite/ListFavoriteFacilities.cs`                                                             | Tạo       | Chứa query và handler lấy trang yêu thích của khách hiện tại, trả `PagedResult<T>`.                                                             |
| domain            | `be_rallyhubv2.domain/repositories/IFavoriteFacilityRepository.cs`                                                                  | Tạo       | Khai báo thao tác kiểm tra cơ sở trong transaction, đọc và cập nhật lượt yêu thích theo cặp user–facility, và truy vấn danh sách có phân trang. |
| infrastructure    | `be_rallyhubv2.infrastructure/persistence/repositories/FavoriteFacilityRepository.cs`                                               | Tạo       | Dùng EF Core và PostgreSQL để đọc trang, khóa dòng cơ sở khi ghi và cập nhật có điều kiện.                                                      |
| api               | `be_rallyhubv2.api/endpoints/FavoriteEndpoints.cs`                                                                                  | Tạo       | Đăng ký API thêm, bỏ và xem danh sách cơ sở yêu thích; cấu hình quyền truy cập và gửi Command/Query qua ISender.                                |
| domain            | `be_rallyhubv2.domain/PermissionCodes.cs`                                                                                           | Sửa       | Khai báo permission đề xuất `FavoriteFacilityManage` với code `favorite_facility.manage`.                                                       |
| infrastructure    | `be_rallyhubv2.infrastructure/persistence/seeding/ReferenceDataSeeder.cs`                                                           | Sửa       | Thêm permission vào `ReferenceData.Permissions` và gán cho `RoleKey.Customer` trong `ReferenceData.RolePermissions`.                            |
| api               | `be_rallyhubv2.api/setup/Auth.cs`                                                                                                   | Sửa       | Cho phép policy chọn đọc quyền trực tiếp, dùng tùy chọn này cho nhóm Favorite. Mặc định của các policy hiện có vẫn dùng cache.                  |
| application       | `be_rallyhubv2.application/features/identity/PermissionService.cs`                                                                  | Sửa       | Thêm tùy chọn bỏ qua cache khi kiểm một permission, dùng lại `IPermissionRepository` cho nhánh đọc trực tiếp.                                   |
| application       | `be_rallyhubv2.application/common/ConstraintViolationBehavior.cs`                                                                   | Sửa       | Map unique index Favorite sang M3 trong `ConstraintErrorMap` để xử lý hai lần insert cùng cặp.                                                  |
| application       | `be_rallyhubv2.application/common/ErrorMessages.resx`, `be_rallyhubv2.application/common/ErrorMessages.vi.resx`                     | Sửa       | Thêm bản dịch Anh và Việt cho M3–M5.                                                                                                            |
| tests.unit        | `be_rallyhubv2.tests.unit/abstractions/ErrorMessagesTests.cs`                                                                       | Sửa       | Thêm `FavoriteFacilityErrors` vào `AllCodes()`.                                                                                                 |
| tests.unit        | `be_rallyhubv2.tests.unit/features/AddFavoriteFacilityTests.cs`, `be_rallyhubv2.tests.unit/features/RemoveFavoriteFacilityTests.cs` | Tạo       | Kiểm tra nhánh từ chối khi cơ sở không hợp lệ hoặc không còn lượt yêu thích, dùng repository giả.                                               |
| tests.integration | `be_rallyhubv2.tests.integration/api/FavoriteFacilityApiTests.cs`                                                                   | Tạo       | Kiểm tra ba API qua HTTP thật với PostgreSQL, gồm quyền, phân trang và request đồng thời.                                                       |

### 2.2 Luồng tổng

```mermaid
flowchart LR
    FE["Frontend"] -->|HTTP và cookie| AUTH["Cookie và permission"]
    AUTH --> EP["FavoriteEndpoints"]
    EP -->|ISender| PL["Pipeline MediatR"]
    PL -->|Command qua transaction| W["Handler thêm hoặc bỏ"]
    PL -->|Query| Q["Handler danh sách"]
    W --> R["FavoriteFacilityRepository"]
    Q --> R
    R --> DB[(PostgreSQL)]
```

### 2.3 Ghi chú thiết kế

- Sử dụng Minimal API và Carter giống `PlatformEndpoints.cs`, dùng lại `MapApiGroup()` và `ToResponse()`.
- API thêm và bỏ yêu thích thành công trả 204, API xem danh sách trả 200 kèm dữ liệu phân trang.
- Lấy ID khách hàng từ `ICurrentUser`, không nhận ID khách hàng từ client. Kiểm tra quyền trực tiếp từ Database để tránh sử dụng quyền cũ.
- Sử dụng lại entity `FavoriteFacility` và bảng có sẵn, không thay đổi cấu trúc Database.
- Khi bỏ yêu thích thì thực hiện xóa mềm. Khi thích lại thì khôi phục bản ghi cũ và cập nhật thời gian yêu thích.
- Sử dụng Command cho thao tác thêm, bỏ yêu thích và Query cho thao tác xem danh sách.  
- Sử dụng lại `TransactionBehavior` cho các thao tác thêm và bỏ yêu thích để đảm bảo tính nhất quán của dữ liệu.
- Sử dụng `PageQuery` và `PagedResult` để phân trang danh sách. Lấy dữ liệu trực tiếp từ Database và không sử dụng cache cho danh sách yêu thích.

## 3. Data Model

Không áp dụng thay đổi schema. Dùng các bảng và configuration đã có.

### 3.1 Entity / bảng

| Entity (bảng)                              | Thay đổi  | Chi tiết                                                                                                                                                    |
| ------------------------------------------ | --------- | ----------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `FavoriteFacility` (`favorite_facilities`) | Không đổi | Lưu `UserId`, `FacilityId` và các trường từ `BaseEntity`. Bỏ thích cập nhật `IsDeleted`. Thích lại bật lại cùng dòng và đặt `CreatedAt` theo lần thích mới. |
| `Facility` (`facilities`)                  | Không đổi | Dùng `Name`, `AddressLine`, `District`, `Province`, `Status`, `IsDeleted`.                                                                                  |
| `FacilityImage` (`facility_images`)        | Không đổi | Lấy `ImageUrl` của ảnh có `IsCover` và chưa xóa. Nếu thiếu ảnh bìa thì trả `null`.                                                                          |
|                                            |           |                                                                                                                                                             |

### 3.2 Ràng buộc: ai đảm bảo

| Ràng buộc                                                           | Database (tên constraint/index)                                                         | Hay handler kiểm                                                                                                            |
| ------------------------------------------------------------------- | --------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------- |
| Tối đa một dòng cho cặp user–facility, kể cả đã xóa mềm             | `ux_favorite_facilities_user_facility`                                                  | Handler phân biệt đã thích, chưa từng thích và đã bỏ; pipeline dịch lỗi insert trùng thành M3.                              |
| Dòng Favorite tham chiếu đến user và facility tồn tại vật lý        | `fk_favorite_facilities_users_user_id`, `fk_favorite_facilities_facilities_facility_id` | Handler kiểm tra trạng thái và xóa mềm của cơ sở theo từng command.                                                         |
| Tối đa một ảnh bìa chưa xóa trên mỗi cơ sở                          | `ux_facility_images_one_cover`                                                          | Query lấy ảnh bìa nếu có.                                                                                                   |
| Chỉ thao tác danh sách của chính chủ; chỉ thêm cơ sở đang hoạt động | —                                                                                       | Handler lấy user từ `ICurrentUser`. Repository truy cập theo đúng user đó. Handler kiểm trạng thái cơ sở trong transaction. |
| Bỏ thích tối đa một lần cho cùng lượt thích                         | —                                                                                       | Repository cập nhật có điều kiện theo user, cơ sở và `IsDeleted = false`; handler trả M4 nếu không có dòng được cập nhật.   |
| Thứ tự, lọc và tổng số của danh sách                                | `ix_favorite_facilities_user_created_at` hỗ trợ truy vấn                                | Query lọc Favorite và cơ sở chưa xóa, sắp xếp `CreatedAt DESC, FacilityId ASC`, dùng cùng bộ lọc cho trang và tổng số.      |

### 3.3 Migration

- Có migration: **Không**. Phù hợp với `touches_db: false`. Thêm permission bằng seeder hiện có.
- Ràng buộc viết SQL thô: Không thêm. Row lock ở mục 9 là thao tác lúc chạy.

## 4. State Diagram

Không áp dụng. Theo mục 4 của US, một cơ sở chỉ đang được khách thích hoặc không. `IsDeleted` là cờ lưu trữ cho thao tác bỏ và thích lại. Trạng thái cơ sở thuộc luồng quản lý cơ sở.

## 5. Business Rules → nơi thực hiện

| Quy tắc (US) | Thực hiện ở | Cách | Lỗi khi vi phạm |
| --- | --- | --- | --- |
| R1 | API authorization | Ba API dùng permission Favorite của Customer. Owner và Staff kèm Customer dùng được. Đọc quyền hiện tại từ DB để tài khoản đã khóa hoặc mất Customer bị từ chối. | `Auth.Unauthorized` (M1), `Auth.Forbidden` (M2) |
| R2 | Handler / Repository | Lấy user từ `ICurrentUser`, mọi đọc và ghi Favorite theo user đó. | Không trả dữ liệu của tài khoản khác. Bỏ mục chỉ tồn tại ở tài khoản khác trả M4. |
| R3 | API / Database | Thao tác theo `FacilityId`. Mỗi cơ sở là một mục trong danh sách. | — |
| R4 | Add handler | Chỉ thêm hoặc thích lại cơ sở `Active` và chưa xóa. Thứ tự ưu tiên với R5 ở trường hợp giao nhau chờ Q1. | `FavoriteFacility.FacilityUnavailable` (M5) |
| R5 | Add handler / Database / Pipeline | Dòng còn hiệu lực trả M3. Unique index bắt insert trùng. Khôi phục dòng cũ dùng cập nhật có điều kiện. | `FavoriteFacility.AlreadyExists` (M3) |
| R6 | Remove handler / Repository | Cập nhật có điều kiện. Dòng không còn hiệu lực hoặc cơ sở đã xóa trả M4. | `FavoriteFacility.NotFound` (M4) |
| R7 | Add handler | Cho phép thêm nhiều cơ sở theo các quy tắc thêm hiện có. | — |
| R8 | List handler / Remove handler | Cơ sở `Inactive` vẫn hiện với `isInactive = true` và vẫn bỏ thích được. | Thích lại khi còn tạm ngưng trả M5. |
| R9 | List handler / Remove handler | Cơ sở đã xóa bị loại khỏi trang và tổng số. Bỏ yêu thích cơ sở đã xóa trả M4. | `FavoriteFacility.NotFound` (M4) khi bỏ |
| R10 | Add handler / List repository | Làm mới thời điểm khi thích lại. Sắp theo thời điểm thích giảm dần và theo `FacilityId` tăng dần khi trùng thời điểm. | — |
| R11 | API / List repository | `PageQuery` và `PaginationRequest` áp mặc định 10, tối đa 100. Đếm tổng trên cùng bộ lọc với trang. | — |

## 6. Internal API

### 6.1 Danh sách endpoint

| Method | URL | Quyền | Mục đích | AC |
| --- | --- | --- | --- | --- |
| POST | `/api/v1/favorites/{facilityId}` | `RequirePermission(PermissionCodes.FavoriteFacilityManage)`, đọc quyền trực tiếp | Thêm hoặc thích lại cơ sở | AC-01, AC-02, AC-03, AC-05, AC-06, AC-08, AC-11 |
| DELETE | `/api/v1/favorites/{facilityId}` | Cùng permission ở group | Bỏ yêu thích | AC-02, AC-03, AC-04, AC-07, AC-09, AC-11 |
| GET | `/api/v1/favorites` | Cùng permission ở group | Xem danh sách chính chủ và tổng số | AC-01, AC-02, AC-03, AC-04, AC-06, AC-07, AC-08, AC-09, AC-10, AC-11, AC-12, AC-13 |

Quy ước chung

- Có dữ liệu trả **200** với object trực tiếp. Thành công không dữ liệu trả **204**.
- Danh sách nhận `?page=&pageSize=` và trả `PagedResult<T>`.
- Lỗi dùng `ProblemDetails` có `code` và `traceId`. Lỗi FluentValidation nếu có dùng `422 Validation.Failed` với `errors[]`.
- JSON camelCase. Đăng nhập bằng cookie HttpOnly. Request ghi từ frontend gửi `Origin` theo CORS và middleware hiện có.

### 6.2 Chi tiết từng API

#### POST /api/v1/favorites/{facilityId}

**Mục đích** — Thêm một cơ sở đang hoạt động vào danh sách của khách hiện tại. **AC** — AC-01, AC-02, AC-03, AC-05, AC-06, AC-08, AC-11. **Quy tắc** — R1–R5, R7, R10.

**Quyền** — Permission Favorite tại group, đọc quyền trực tiếp.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| path | `facilityId` | Guid | Có | ID cơ sở. |

Ví dụ `POST /api/v1/favorites/6d131f3b-b575-4d45-ae9d-cabcdfc04410`. Không có body.

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `facilityId` | Bind được thành Guid. GUID hợp lệ đi tiếp đến kiểm tra cơ sở. | `Common.BadRequest` khi binding lỗi |

**Xử lý**

1. Sau khi qua authorization, gửi `AddFavoriteFacilityCommand`. Transaction behavior mở transaction. Handler lấy user từ `ICurrentUser`.
2. Repository đọc và khóa chia sẻ dòng cơ sở chưa xóa theo mục 9. Handler kiểm trạng thái cơ sở và lượt thích theo cặp user–facility. Kiểm cả dòng Favorite đã xóa mềm; giới hạn truy vấn vào đúng cặp.
3. Cơ sở không tồn tại, đã xóa hoặc không hoạt động trả M5. Dòng Favorite còn hiệu lực trả M3. Nếu cùng thỏa điều kiện M3 và M5, áp dụng kết quả Q1 sau khi Leader chốt.
4. Với cặp chưa có dòng, đăng ký insert. Với dòng đã xóa mềm, cập nhật có điều kiện `IsDeleted = true` để khôi phục và làm mới `CreatedAt`, `UpdatedAt`. Nếu cập nhật 0 dòng do request khác đã khôi phục, trả M3.
5. Transaction behavior lưu, commit khi thành công. Lỗi insert trùng được rollback và map sang M3.

**Response 204** — Không body.

**Lỗi**

| HTTP | `code`                                 | Khi nào                                                      |
| ---- | -------------------------------------- | ------------------------------------------------------------ |
| 400  | `Common.BadRequest`                    | ID sai định dạng.                                            |
| 401  | `Auth.Unauthorized`                    | M1, chưa đăng nhập.                                          |
| 403  | `Auth.Forbidden`                       | M2, thiếu permission.                                        |
| 403  | `Common.OriginNotAllowed`              | Middleware từ chối Origin.                                   |
| 409  | `FavoriteFacility.AlreadyExists`       | M3, cơ sở đã có trong danh sách.                             |
| 409  | `Common.ConcurrencyConflict`           | Xung đột transaction ngoài các ca thêm trùng đã xử lý riêng. |
| 422  | `FavoriteFacility.FacilityUnavailable` | M5, cơ sở không tồn tại hoặc không hoạt động.                |

Ví dụ lỗi

```json
{
"title":"Conflict",
"status":409,"detail":"Cơ sở đã có trong danh sách yêu thích",
"code":"FavoriteFacility.AlreadyExists",
"traceId":"example"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as FavoriteEndpoints
    participant P as Pipeline
    participant H as AddFavoriteFacilityHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL
    C->>E: POST /api/v1/favorites/{facilityId}
    E->>E: Kiểm cookie, permission và binding
    E->>P: Send AddFavoriteFacilityCommand
    P->>DB: BEGIN
    P->>H: Handle
    H->>R: Đọc cơ sở và lượt thích theo cặp
    R->>DB: Khóa chia sẻ cơ sở, đọc Favorite
    alt Trả M3 hoặc M5 theo trạng thái và Q1
        H-->>P: Failure
        P->>DB: ROLLBACK
        P-->>E: Failure
        E-->>C: 409 hoặc 422 ProblemDetails
    else Có thể thêm
        H->>R: Đăng ký insert hoặc cập nhật có điều kiện
        alt Cập nhật 0 dòng khi thích lại
            H-->>P: Failure M3
            P->>DB: ROLLBACK
            P-->>E: Failure M3
            E-->>C: 409 ProblemDetails
        else Đã đăng ký ghi hoặc cập nhật 1 dòng
            H-->>P: Success
            P->>DB: SaveChanges
            alt Unique index từ chối insert
                P->>DB: ROLLBACK
                P-->>E: Failure M3
                E-->>C: 409 ProblemDetails
            else Ghi thành công
                P->>DB: COMMIT
                P-->>E: Success
                E-->>C: 204
            end
        end
    end
```

#### DELETE /api/v1/favorites/{facilityId}

**Mục đích** — Bỏ yêu thích một cơ sở trong danh sách của khách hiện tại. **AC** — AC-02, AC-03, AC-04, AC-07, AC-09, AC-11. **Quy tắc** — R1–R3, R6, R8, R9.

**Quyền** — Permission Favorite tại group, đọc quyền trực tiếp.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| path | `facilityId` | Guid | Có | ID cơ sở cần bỏ yêu thích. |

Ví dụ `DELETE /api/v1/favorites/6d131f3b-b575-4d45-ae9d-cabcdfc04410`. Không có body.

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `facilityId` | Bind được thành Guid. | `Common.BadRequest` khi binding lỗi |

**Xử lý**

1. Sau khi qua authorization, gửi `RemoveFavoriteFacilityCommand`. Transaction behavior mở transaction. Handler lấy user từ `ICurrentUser`.
2. Repository đọc và khóa chia sẻ dòng cơ sở chưa xóa. Nếu cơ sở không tồn tại hoặc đã xóa, trả M4. Cơ sở tạm ngưng vẫn xử lý tiếp.
3. Cập nhật theo `UserId`, `FacilityId` và `IsDeleted = false`. Đặt `IsDeleted = true` và cập nhật `UpdatedAt`. Nếu số dòng cập nhật bằng 0, trả M4.
4. Transaction behavior commit khi thành công, rollback khi thất bại.

**Response 204** — Không body.

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Common.BadRequest` | ID sai định dạng. |
| 401 | `Auth.Unauthorized` | M1, chưa đăng nhập. |
| 403 | `Auth.Forbidden` | M2, thiếu permission. |
| 403 | `Common.OriginNotAllowed` | Middleware từ chối Origin. |
| 404 | `FavoriteFacility.NotFound` | M4, cơ sở không còn trong danh sách. |
| 409 | `Common.ConcurrencyConflict` | Xung đột transaction ngoài ca bỏ trùng đã xử lý riêng. |

Ví dụ lỗi

```json
{
"title":"Not Found",
"status":404,"detail":"Cơ sở không có trong danh sách yêu thích",
"code":"FavoriteFacility.NotFound",
"traceId":"example"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as FavoriteEndpoints
    participant P as Pipeline
    participant H as RemoveFavoriteFacilityHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL
    C->>E: DELETE /api/v1/favorites/{facilityId}
    E->>E: Kiểm cookie, permission và binding
    E->>P: Send RemoveFavoriteFacilityCommand
    P->>DB: BEGIN
    P->>H: Handle
    H->>R: Kiểm cơ sở và bỏ thích theo cặp
    R->>DB: Khóa chia sẻ cơ sở chưa xóa
    opt Cơ sở chưa xóa
        R->>DB: UPDATE Favorite đang có hiệu lực
    end
    alt Cơ sở không còn hoặc cập nhật 0 dòng
        H-->>P: Failure M4
        P->>DB: ROLLBACK
        P-->>E: Failure M4
        E-->>C: 404 ProblemDetails
    else Cập nhật 1 dòng
        H-->>P: Success
        P->>DB: SaveChanges và COMMIT
        P-->>E: Success
        E-->>C: 204
    end
```

#### GET /api/v1/favorites

**Mục đích** — Xem danh sách cơ sở yêu thích của khách hiện tại. **AC** — AC-01–AC-04, AC-06–AC-13. **Quy tắc** — R1–R3, R8–R11.

**Quyền** — Permission Favorite tại group, đọc quyền trực tiếp.Có migration: ￼￼Không￼￼. Phù hợp với ￼￼touches_db: false￼￼. Thêm permission bằng seeder hiện có.
- Ràng buộc viết SQL thô: Không thêm. Row lock ở mục 9 là thao tác lúc chạy.

**Request**

| Vị trí | Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- | --- |
| query | `page` | int | Không | Trang bắt đầu từ 1. |
| query | `pageSize` | int | Không | Mặc định 10, tối đa 100. |

Ví dụ `GET /api/v1/favorites?page=1&pageSize=10`. Không có body.

**Validation**

| Trường | Luật | Mã lỗi |
| --- | --- | --- |
| `page` | Bind số nguyên; bỏ trống hoặc nhỏ hơn 1 dùng trang 1 theo `PaginationRequest`. | `Common.BadRequest` khi binding lỗi |
| `pageSize` | Bind số nguyên; bỏ trống hoặc nhỏ hơn 1 dùng 10, trên 100 lấy 100. | `Common.BadRequest` khi binding lỗi |

**Xử lý**

1. Bind `[AsParameters] PageQuery`, đổi sang `PaginationRequest` và gửi `ListFavoriteFacilitiesQuery`. Handler lấy user từ `ICurrentUser`.
2. Repository đọc `AsNoTracking()`, lọc Favorite còn hiệu lực của user hiện tại và cơ sở chưa xóa. Dùng cùng bộ lọc cho tổng và dữ liệu trang. Giữ cơ sở tạm ngưng.
3. Sắp `CreatedAt DESC, FacilityId ASC` trước khi phân trang. Chiếu tên, địa chỉ ghép từ các trường của `Facility`, ảnh bìa nếu có và dấu tạm ngưng theo `FacilityStatus.Inactive`.
4. Trả `PagedResult<T>`. Khi khách chưa thích cơ sở nào, trả `items: []` và `totalCount: 0`.

**Response 200**

```json
{
  "items": [{
    "facilityId": "6d131f3b-b575-4d45-ae9d-cabcdfc04410",
    "name": "Sân Cầu Lông Quận 7",
    "address": "12 Nguyễn Văn Linh, Quận 7, TP.HCM",
    "coverImageUrl": null,
    "isInactive": false
  }],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

**Lỗi**

| HTTP | `code` | Khi nào |
| --- | --- | --- |
| 400 | `Common.BadRequest` | Tham số phân trang sai kiểu. |
| 401 | `Auth.Unauthorized` | M1, chưa đăng nhập. |
| 403 | `Auth.Forbidden` | M2, thiếu permission. |

Ví dụ lỗi theo bản dịch dùng chung hiện tại

```json
{
"title":"Forbidden",
"status":403,"detail":"Bạn không có quyền thực hiện thao tác này.",
"code":"Auth.Forbidden",
"traceId":"example"
}
```

**Sequence**

```mermaid
sequenceDiagram
    actor C as Client
    participant E as FavoriteEndpoints
    participant P as Pipeline
    participant H as ListFavoriteFacilitiesHandler
    participant R as FavoriteFacilityRepository
    participant DB as PostgreSQL
    C->>E: GET /api/v1/favorites?page=1&pageSize=10
    E->>E: Kiểm cookie, permission và binding
    E->>P: Send ListFavoriteFacilitiesQuery
    P->>H: Handle
    H->>R: Đọc danh sách theo user và phân trang
    R->>DB: Đếm và đọc trang theo cùng bộ lọc
    DB-->>R: Các mục và tổng số
    R-->>H: Các mục và tổng số
    H-->>P: Success PagedResult
    P-->>E: Success PagedResult
    E-->>C: 200
```

## 7. Activity Diagram

```mermaid
flowchart TD
    S["Yêu cầu thêm hoặc bỏ"] --> A{"Có quyền và request hợp lệ?"}
    A -->|Không| F["Trả lỗi HTTP"]
    A -->|Có| L["Mở transaction và khóa chia sẻ cơ sở"]
    L --> T{"Thao tác"}
    T -->|Thêm| C{"Kiểm cơ sở và dòng Favorite"}
    C -->|Chồng điều kiện M3 và M5| Q["Kết quả chờ Q1"]
    C -->|Không đủ điều kiện hoặc đã thích| E["Rollback và trả M3 hoặc M5"]
    C -->|Có thể thêm| W["Insert hoặc khôi phục có điều kiện"]
    W -->|Trùng hoặc khôi phục 0 dòng| E
    W -->|Thành công| OK["Commit và trả 204"]
    T -->|Bỏ| B{"Cơ sở chưa xóa và cập nhật được 1 dòng?"}
    B -->|Không| N["Rollback và trả M4"]
    B -->|Có| OK
```

## 8. Error Codes

| Code | HTTP | Tiếng Việt (`ErrorMessages.vi.resx`) | Tiếng Anh (`ErrorMessages.resx`) | Thông báo US | API |
| --- | --- | --- | --- | --- | --- |
| `Auth.Unauthorized` (có sẵn) | 401 | Bạn chưa đăng nhập. | You are not signed in. | M1, xem Q2 | POST, DELETE, GET |
| `Auth.Forbidden` (có sẵn) | 403 | Bạn không có quyền thực hiện thao tác này. | You do not have permission to do this. | M2, xem Q2 | POST, DELETE, GET |
| `FavoriteFacility.AlreadyExists` | 409 | Cơ sở đã có trong danh sách yêu thích | This facility is already in your favorites. | M3 | POST |
| `FavoriteFacility.NotFound` | 404 | Cơ sở không có trong danh sách yêu thích | This facility is not in your favorites. | M4 | DELETE |
| `FavoriteFacility.FacilityUnavailable` | 422 | Cơ sở không tồn tại hoặc không hoạt động | This facility does not exist or is not active. | M5 | POST |


## 9. Concurrency & Transaction

| Tình huống | Điều gì chặn | Kết quả người dùng thấy |
| --- | --- | --- |
| Hai POST khi cặp user–facility chưa có dòng | Unique index `ux_favorite_facilities_user_facility`. Transaction thua rollback, `ConstraintErrorMap` map lỗi thành M3. | Một 204, một 409 M3, còn đúng một dòng. |
| Hai POST khi cặp user–facility đã bỏ thích | Cùng cập nhật dòng cũ với điều kiện `is_deleted = true`, kiểm số dòng đổi. | Một 204, một 409 M3, còn đúng một dòng được khôi phục. |
| Hai DELETE cùng một lượt thích | Cùng cập nhật với điều kiện `is_deleted = false`. PostgreSQL kiểm lại điều kiện sau khi transaction giữ dòng commit. | Một 204, một 404 M4. |
| Gửi lại POST sau khi mất response, cơ sở vẫn hoạt động | Handler thấy lượt thích đang có hiệu lực hoặc unique index bắt insert trùng. | 409 M3 và danh sách vẫn có một mục. |
| Cơ sở đổi trạng thái hoặc bị xóa cùng lúc với command | Đề xuất khóa dòng cơ sở bằng `FOR SHARE` trong transaction trước khi xét trạng thái và ghi Favorite. Khóa này xung đột với cập nhật trạng thái hoặc xóa của cùng cơ sở. Hai command Favorite vẫn có thể cùng đọc cơ sở, rồi cạnh tranh ở dòng Favorite. | Áp dụng quy tắc trên trạng thái thấy sau khi lấy được khóa. Lỗi phối hợp R4/R5 theo Q1. |

## 10. Test Plan

Integration test dùng `AuthApiFactory`, PostgreSQL Testcontainers và cookie thật. Các request ghi gửi Origin hợp lệ. Ca đồng thời dùng request riêng và kiểm cả status, code và số dòng thực tế. Mỗi test gắn `[Trait("Spec", "TDD-FAVORITE-001/Txx")]`.

| ID | AC / R / Code | Loại | Given | When | Then |
| --- | --- | --- | --- | --- | --- |
| T01 | AC-01 / R3 | Integration | Customer và cơ sở Active có 6 sân, có tên, địa chỉ và ảnh bìa | POST rồi GET | 204 rồi 200; đúng một mục trùng ID, tên, địa chỉ và ảnh bìa. |
| T02 | AC-02 / R1 / M1 | Integration | Request hợp lệ, không có cookie | Gọi cả ba API | Cả ba trả 401 `Auth.Unauthorized`. |
| T03 | AC-03 / R1 / M2 | Integration | Admin-only, Owner + Customer và Staff + Customer | Mỗi tài khoản gọi cả ba API với fixture phù hợp | Admin-only nhận 403 `Auth.Forbidden`; hai tài khoản có Customer thêm 204, xem 200 và bỏ 204. |
| T04 | AC-04 / R2 | Integration | An đã thích ba cơ sở, Bình chưa thích | Bình GET và DELETE một cơ sở An thích | Bình thấy danh sách rỗng và nhận 404 M4; danh sách An vẫn có ba mục. |
| T05 | AC-05 / R4 / M5 / `FavoriteFacility.FacilityUnavailable` | Integration | Bốn cơ sở ở Draft, PendingApproval, Rejected, Inactive, một cơ sở đã xóa và một ID không tồn tại | POST từng ID | Cả sáu trả 422 M5 và không tạo lượt thích. |
| T06 | AC-06 / R5 / M3 / `FavoriteFacility.AlreadyExists` | Integration | Cơ sở Active | POST hai lần rồi GET | Lần đầu 204, lần sau 409 M3; chỉ một mục. |
| T07 | AC-07 / R6 / M4 / `FavoriteFacility.NotFound` | Integration | Customer có một lượt thích | DELETE, GET, rồi DELETE lần nữa | 204, tổng giảm một, lần bỏ sau 404 M4. |
| T08 | AC-08 / R7 | Integration | Có 101 cơ sở Active | POST lần lượt cả 101 rồi GET | 101 request trả 204, tổng bằng 101. |
| T09 | AC-09 / R8 | Integration | Customer thích ba cơ sở, một cơ sở chuyển Inactive | GET, DELETE cơ sở Inactive rồi GET | Trang đầu có đủ ba mục, mục Inactive có dấu tạm ngưng, DELETE 204 và tổng còn hai. |
| T10 | AC-10 / R9 | Integration | Thích ba cơ sở, sau đó xóa mềm một cơ sở | GET | Cơ sở đã xóa vắng mặt, tổng bằng hai. |
| T11 | AC-11 / R10 | Integration | Hai cơ sở Active A và B, các lần thích có thời điểm phân biệt | Thích A, thích B, bỏ A, thích lại A, rồi GET | A đứng trước B và dòng A được dùng lại. |
| T12 | AC-12 / R11 | Integration | Hai fixture có 25 và 101 lượt thích | Xin trang 1 và 3 mặc định cho 25; xin `pageSize=200` cho 101 | Trang có 10 và 5 mục, tổng 25. Với 101, trang có 100 mục và tổng 101. |
| T13 | AC-13 / R2 | Integration | Customer chưa thích cơ sở nào | GET | 200, `items=[]`, `totalCount=0`. |
| T14 | US mục 9 / R5 / M3 | Integration | Cơ sở Active và chưa có dòng cho cặp user–facility | Gửi hai POST đồng thời | Một 204, một 409 M3; kiểm đúng một dòng vật lý. |
| T15 | US mục 9 / R10 / M3 | Integration | Cặp user–facility có dòng đã xóa mềm | Gửi hai POST đồng thời | Một 204, một 409 M3; dùng lại ID cũ và làm mới thời điểm thích. |
| T16 | US mục 9 / R6 / M4 | Integration | Một lượt thích đang có hiệu lực | Gửi hai DELETE đồng thời | Một 204, một 404 M4; giữ một dòng đã xóa mềm. |
| T17 | US mục 9 / R5 / M3 | Integration | POST đầu đã commit và client bỏ qua response | POST lại rồi GET | 409 M3 và chỉ một mục. |
| T18 | US mục 9 / R9 / M4 | Integration | Cơ sở đã thích bị xóa mềm | DELETE | 404 M4. |
| T19 | US mục 9 / R4, R8 / M5 | Integration | Cơ sở đã thích chuyển Inactive | DELETE rồi POST | DELETE 204, POST 422 M5. |
| T20 | US mục 9 / R1 / M2 | Integration | Customer đã đăng nhập và dùng được Favorite | Khóa tài khoản hoặc gỡ Customer trong DB, rồi gọi cả ba API bằng cookie cũ | Cả ba trả 403 `Auth.Forbidden` sau khi thay đổi commit, trong giới hạn một phút. |
| T21 | US mục 3 / R3 | Integration | Cơ sở đã thích thiếu ảnh bìa hoặc ảnh bìa đã xóa mềm | GET | Mục vẫn hiện với `coverImageUrl: null`. |
| T22 | R4 / M5 | Unit | Repository giả trả cơ sở không hoạt động, lượt thích vắng mặt | Gọi Add handler | Failure `FavoriteFacility.FacilityUnavailable`; không gọi thao tác ghi. |
| T23 | R6 / M4 | Unit | Cơ sở tồn tại, cập nhật có điều kiện trả 0 | Gọi Remove handler | Failure `FavoriteFacility.NotFound`. |
| T24 | M3–M5 | Unit | Ba mã từ `FavoriteFacilityErrors` | Chạy kiểm tra resource qua `AllCodes()` | Mỗi mã có thông báo Anh và Việt. |
| T25 | R4, R5 / Q1 | Integration | Cơ sở đã thích chuyển Inactive và lượt thích vẫn còn | POST lại | Kỳ vọng M3 hoặc M5 chờ Q1. Chốt assertion trước khi duyệt. |

## 11. External API

Không áp dụng. Danh sách đọc URL ảnh đã lưu trong dữ liệu cơ sở. Ba use case dùng PostgreSQL và các thành phần nội bộ hiện có.

## 12. Rủi ro & câu hỏi

| # | Nội dung | Trạng thái |
| --- | --- | --- |
| Q1 | Cơ sở đã có trong danh sách nhưng chuyển tạm ngưng, khách gửi POST lần nữa. R4 dẫn đến M5, R5 dẫn đến M3. Leader chốt lỗi ưu tiên để hoàn tất thứ tự kiểm và kỳ vọng T25. | [Cần xác nhận] |
| Q2 | M1/M2 trong US dùng câu khác bản dịch dùng chung `Auth.Unauthorized` và `Auth.Forbidden`. Leader xác nhận có thể dùng code và thông báo chung hay cần hiển thị đúng câu của US cho Favorite. Giữ code chung trong draft, chờ chốt nội dung hiển thị. | [Cần xác nhận] |

## 13. References

- US — [US-FAVORITE-001](../stories/US-FAVORITE-001-co-so-yeu-thich.md), mục 3, 5, 6, 8–10.
- ADR — [ADR-002](../decisions/ADR-002-mediatr-pipeline.md), [ADR-006](../decisions/ADR-006-cookie-httponly.md), [ADR-007](../decisions/ADR-007-khoa-san-theo-thu-tu.md), [ADR-008](../decisions/ADR-008-result-va-loi-song-ngu.md), [ADR-009](../decisions/ADR-009-tai-khoan-nhieu-vai-tro.md).
- Database — [Database overview](../database/overview.md), [FavoriteFacilityConfiguration](../../../be_rallyhubv2.infrastructure/persistence/configurations/FavoriteFacilityConfiguration.cs#L9), [Initial migration](../../../be_rallyhubv2.infrastructure/persistence/Migrations/20261123161055_Initial.cs#L674), [AuditableEntityInterceptor](../../../be_rallyhubv2.infrastructure/persistence/AuditableEntityInterceptor.cs#L26).
- Code mẫu — [PlatformEndpoints](../../endpoints/PlatformEndpoints.cs#L12), [ApiEndpoint](../../endpoints/ApiEndpoint.cs#L12), [PageQuery](../../endpoints/PageQuery.cs#L6), [Pagination](../../../be_rallyhubv2.application/common/Pagination.cs#L3), [TransactionBehavior](../../../be_rallyhubv2.application/common/TransactionBehavior.cs#L12), [RefreshTokenRepository](../../../be_rallyhubv2.infrastructure/persistence/repositories/RefreshTokenRepository.cs#L13).
- Quyền và lỗi — [Auth](../../setup/Auth.cs#L81), [ErrorHandling](../../setup/ErrorHandling.cs#L50), [PermissionService](../../../be_rallyhubv2.application/features/identity/PermissionService.cs#L12), [PermissionRepository](../../../be_rallyhubv2.infrastructure/persistence/repositories/PermissionRepository.cs#L8), [ReferenceDataSeeder](../../../be_rallyhubv2.infrastructure/persistence/seeding/ReferenceDataSeeder.cs#L79).

## Change Log

| Version | Ngày       | Ai                | Thay đổi                                                                   |
| ------- | ---------- | ----------------- | -------------------------------------------------------------------------- |
| 1       | 2026-12-15 | <github username> | Hoàn thiện bản draft từ kiến trúc đến Test Plan, ghi hai câu hỏi chờ chốt. |
