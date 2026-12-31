# Database — tổng quan cho người và AI

> Database là **code first**. Nguồn sự thật về bảng, cột, ràng buộc là **code**, không phải file này.
> File này chỉ ghi phần code không nói được: các cụm làm gì, liên hệ ra sao, từ khóa nghiệp vụ, luật nằm ở đâu.
> **Không** có danh sách cột ở đây. Muốn biết cột thì mở entity.

## 1. Tra cứu ở đâu (nguồn sự thật)

| Cần biết | Mở file |
|---|---|
| Bảng có cột gì | `be_rallyhubv2.domain/entities/<Entity>.cs` |
| Giá trị enum | `be_rallyhubv2.domain/enums/<Enum>.cs` |
| Ràng buộc, index, check, quan hệ | `be_rallyhubv2.infrastructure/persistence/configurations/<Entity>Configuration.cs` |
| Quy ước chung (enum, UTC, xóa FK) | `be_rallyhubv2.infrastructure/persistence/AppDbContext.cs`, `configurations/BaseEntityConfiguration.cs` |
| Schema thật đang chạy | `persistence/Migrations/AppDbContextModelSnapshot.cs` |
| Ràng buộc viết bằng SQL thô | `persistence/Migrations/*.cs` (tìm `migrationBuilder.Sql`) |
| Dữ liệu seed (role, permission, config) | `persistence/seeding/ReferenceDataSeeder.cs` |
| Khóa cấu hình hợp lệ và khoảng giá trị | `be_rallyhubv2.domain/PlatformConfigRules.cs` |

**Không đoán cột. Không lấy cột từ tài liệu cũ.** File này và code mâu thuẫn thì **code đúng**, và file này cần sửa.

## 2. Quy ước chung (đã có trong code)

| Quy ước | Ở đâu |
|---|---|
| Mọi entity kế thừa `BaseEntity`: `Id` (Guid), `CreatedAt`, `UpdatedAt`, `IsDeleted` | `domain/entities/BaseEntity.cs` |
| `Id` là UUID do **EF sinh phía C#**, database không có default cho `id` (riêng `created_at` có default `now()`) | `BaseEntityConfiguration.cs` |
| Tên bảng, cột viết `snake_case` | `UseSnakeCaseNamingConvention()` trong `persistence/DbExtensions.cs` |
| Enum lưu chuỗi `varchar(30)`, dạng `UPPER_SNAKE` (vd `PENDING_PAYMENT`) | `ConfigureConventions` trong `AppDbContext.cs`, `EnumStringConverter` |
| `DateTimeOffset` luôn lưu UTC (`timestamptz`) | `UtcDateTimeOffsetConverter`, xem ADR-005 |
| Mọi khóa ngoại `ON DELETE RESTRICT` (không xóa dây chuyền) | Vòng lặp `DeleteBehavior.Restrict` trong `AppDbContext.cs` |
| **Xóa mềm**: `Remove()` thành `IsDeleted = true`; mọi truy vấn tự lọc `IsDeleted == false` | `AuditableEntityInterceptor.cs` + `HasQueryFilter` |
| `CreatedAt`, `UpdatedAt` tự gán khi lưu | `AuditableEntityInterceptor.cs` |
| Tiền là `bigint` (`long`, đồng). Tỷ lệ phần trăm (vd `CommissionRate`) mới dùng `decimal` | Entity, ADR-004 |
| Ngày, giờ trong ngày: `DateOnly`, `TimeOnly`, hiểu theo giờ Việt Nam. `day_of_week` theo ISO: 1 = thứ Hai ... 7 = Chủ nhật | Entity, ADR-005 |

## 3. Luật nằm ở database hay ở application

Đây là chỗ dễ nhầm nhất. Thiết kế có nhiều luật, nhưng **chỉ một phần được database chặn**.

| Loại luật | Ai đảm bảo | Ví dụ |
|---|---|---|
| Unique, check, khóa ngoại, exclusion | **Database** (khai báo trong configuration hoặc migration) | Không trùng giờ trên một sân; mỗi khách dùng một mã giảm giá một lần |
| Giá trị enum hợp lệ, giá trị mặc định | **Enum C# + entity** (database không có `CHECK` cho enum) | `BookingStatus` |
| Máy trạng thái (trạng thái nào được chuyển sang trạng thái nào) | **Application** (handler) | `PENDING_PAYMENT → CONFIRMED` |
| Luật giữa nhiều bảng ("cross-table invariant") | **Application**, trong cùng transaction | Booking chỉ thuộc một cơ sở |
| Liên kết đa hình (`target_type` + `target_id`) | **Application** kiểm `target_id` tồn tại (không có FK vật lý) | `campaign_targets`, `reports` |

Khi viết handler: **đừng giả định database sẽ chặn hộ**. Mở configuration xem ràng buộc có thật không. Không có thì handler phải kiểm.

Hai ràng buộc quan trọng nhất của database:
- `ex_booking_details_court_time_overlap`: exclusion constraint (GiST) chống đặt trùng giờ trên cùng sân, chỉ tính detail `PENDING_PAYMENT`/`CONFIRMED` chưa xóa. Viết bằng **SQL thô trong migration** `20261123161055_Initial.cs`, không nằm trong configuration.
- `ux_bookings_user_campaign_code`: mỗi khách dùng mỗi mã một lần (trong `BookingConfiguration.cs`). Vi phạm trả lỗi PostgreSQL `23505`.

## 4. Chín cụm và liên hệ

```
                 ┌──────────── Identity (user, role, owner) ────────────┐
                 │                                                      │
                 ▼                                                      ▼
 Setup sân (facility, court, template, slot) ◀── Campaign (giảm giá)  Report
                 │                                      │
                 ▼                                      ▼
            Booking (đơn đặt + chi tiết) ◀──────────────┘
                 │
        ┌────────┼──────────────┐
        ▼        ▼              ▼
   Giao dịch  Feedback      Favorite
   (hoa hồng)

 Platform (configs, notifications): dùng chung cho mọi cụm
```

| Cụm | Bảng chính | Làm gì |
|---|---|---|
| **Identity** | `users`, `user_profiles`, `roles`, `permissions`, `role_permissions`, `user_roles`, `user_external_logins`, `refresh_tokens`, `owner_requests`, `owner_request_documents`, `owner_profiles`, `user_bank_accounts` | Tài khoản, đăng nhập (mật khẩu hoặc Google), phân quyền RBAC, đăng ký làm chủ sân |
| **Setup sân** | `facilities`, `facility_images`, `facility_staffs`, `courts`, `schedule_templates`, `template_slots`, `court_slot_blocks`, `court_slot_groups`, `court_slot_group_items`, `court_price_overrides` | Chủ sân tạo cơ sở, sân, khung giờ, giá, khóa giờ, gộp giờ |
| **Booking** | `bookings`, `booking_details` | Khách đặt sân, giữ chỗ, thanh toán, hủy, hoàn tất |
| **Campaign** | `campaigns`, `campaign_codes`, `campaign_targets` | Chương trình giảm giá của Admin hoặc Owner |
| **Giao dịch** | `owner_payment_accounts`, `bank_transactions`, `commissions`, `commission_settlements` | Ghi nhận tiền vào qua SePay, hoa hồng Owner nợ sàn, đối soát theo kỳ |
| **Feedback** | `feedbacks`, `feedback_replies` | Đánh giá sân sau khi chơi, đánh giá nền tảng |
| **Report** | `reports`, `report_messages` | Kênh hỗ trợ giữa người dùng và Admin |
| **Favorite** | `favorite_facilities` | Người dùng yêu thích cơ sở (không phải từng sân) |
| **Platform** | `configs`, `notifications` | Cấu hình theo phạm vi, thông báo trong ứng dụng |

## 5. Từ điển nghiệp vụ

| Từ | Nghĩa |
|---|---|
| **Facility** (cơ sở) | Một địa điểm kinh doanh của chủ sân, gồm nhiều sân |
| **Court** (sân) | Một sân cụ thể trong cơ sở. Mỗi sân dùng một `ScheduleTemplate` |
| **Owner** (chủ sân) | User có `owner_profiles`, được duyệt qua `owner_requests` |
| **Staff** | User được chủ sân gán vào cơ sở (`facility_staffs`), chỉ thao tác trên cơ sở đó |
| **ScheduleTemplate** | Mẫu lịch tuần: giờ mở, giờ đóng, độ dài một slot. `DRAFT` thì sửa cấu trúc được; `ACTIVE` thì chỉ sửa giá |
| **TemplateSlot** | Một khung giờ lặp lại hằng tuần trong template (vd thứ Hai 05:00–06:00, 100.000đ). **Không** sinh dòng cho từng ngày tương lai |
| **CourtSlotBlock** | Khóa một slot của sân (theo ngày cụ thể hoặc lặp lại), không cho đặt |
| **CourtSlotGroup** | Gộp ≥ 2 slot liên tiếp cùng ngày thành một gói. Giá = tổng giá các slot |
| **CourtPriceOverride** | Đổi giá một slot cho một ngày cụ thể trong tương lai |
| **Booking** | Một lần checkout của khách, chỉ thuộc **một cơ sở**. Mã giảm giá và thao tác hủy của khách áp cho cả booking |
| **BookingDetail** | Một khoảng giờ thật trên một sân trong booking. Giá được **snapshot** lúc đặt |
| **Snapshot** | Chép giá hoặc kết quả giảm giá vào booking tại thời điểm đặt. Đổi giá hoặc config sau đó không ảnh hưởng booking cũ |
| **Payment hold** | Booking `PENDING_PAYMENT` giữ chỗ tới `payment_expires_at` (config `payment_hold_minutes`), quá hạn thì `EXPIRED` |
| **Campaign / CampaignCode** | Chương trình giảm giá / mã cụ thể (`PUBLIC` hiển thị, `PRIVATE` phải nhập). Một booking dùng tối đa một mã |
| **Commission** (hoa hồng) | Phí Owner nợ sàn, tính trên các detail `COMPLETED`, theo `platform_fee_percent` |
| **Platform subsidy** | Phần sàn bù cho Owner khi khách dùng mã của sàn; trừ vào hoa hồng |
| **Settlement** (đối soát) | Gom hoa hồng của một Owner trong một kỳ; Owner chuyển tiền về tài khoản Admin với `settlement_code` |

## 6. Mô hình tiền (đọc trước khi đụng Booking hoặc Giao dịch)

- Khách chuyển tiền sân **thẳng vào tài khoản của Owner** (SePay của từng Owner). **Sàn không giữ tiền.** Không có escrow, payout hay ví.
- Sàn chỉ ghi nhận **hoa hồng Owner nợ sàn** khi booking hoàn tất, rồi gom theo kỳ thành bảng đối soát.
- Hoàn tiền khi hủy do **Owner** thực hiện (tiền đang ở Owner). Mức hoàn theo config `refund_before_hours`.
- Webhook SePay chỉ **ghi** `bank_transactions`. Việc khớp `booking_code` hay `settlement_code` do worker làm sau.

Luồng: khách đặt → quét QR vào tài khoản Owner → webhook ghi giao dịch → worker khớp, booking `CONFIRMED` → qua giờ chơi thì `COMPLETED` → tạo `commissions` → định kỳ gom thành `commission_settlements` → Owner trả, `PAID` → quá hạn thì `OVERDUE`, có thể chuyển cơ sở sang `INACTIVE`.

## 7. Cấu hình (`configs`)

- Đọc config của cơ sở: lấy dòng `FACILITY` của cơ sở đó nếu có, **không có thì lấy dòng `PLATFORM`** cùng key.
- Đổi config chỉ áp cho dữ liệu mới. Dữ liệu đã snapshot không đổi theo.
- Khóa hiện có và khoảng hợp lệ: `PlatformConfigRules.Ranges` (`platform_fee_percent`, `payment_hold_minutes`, `settlement_period_days`, `advance_booking_days`, `min_booking_minutes`, `refund_before_hours`).
- Thêm khóa mới: thêm vào **cả** `PlatformConfigRules` và `ReferenceData.PlatformConfigs` trong `ReferenceDataSeeder.cs`.

## 8. Đã làm và chưa làm

| Phần | Trạng thái |
|---|---|
| Schema đủ 9 cụm (38 bảng) | Đã có |
| Use case: identity (login, Google, refresh, logout, me), platform config | Đã có |
| Use case đặt sân, thanh toán, hủy, hoa hồng, campaign, feedback, report, favorite | **Chưa có**, mới có schema |
| Webhook SePay, worker khớp giao dịch, job hết hạn, job hoàn tất, job đối soát | **Chưa có** |

Các luồng ở mục 6 là **thiết kế đã chốt**. Phần chưa có code thì làm theo User Story và TDD đã duyệt (`docs/stories/`, `docs/tdd/`). Luật chi tiết của từng cụm sẽ ghi trong `docs/database/<cụm>.md` khi bắt đầu làm cụm đó.

## 9. Khi sửa database

1. Sửa entity hoặc configuration, rồi tạo migration trong **cùng PR** (lệnh ở `README.md`). CI đỏ nếu quên.
2. Không sửa migration đã merge. Tạo migration mới.
3. Không nới hay xóa constraint để "cho chạy được".
4. Thêm, bỏ hoặc đổi nghĩa một bảng, một cụm, một khái niệm thì cập nhật file này trong cùng PR. Chỉ thêm, bỏ cột thì **không** cần sửa file này.
