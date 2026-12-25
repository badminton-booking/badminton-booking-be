---
id: US-IDENTITY-005
title: Khách xem đơn xin làm chủ sân của mình
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-004]
touches_db: false
updated: 2026-12-25
---

# US-IDENTITY-005: Khách xem đơn xin làm chủ sân của mình

## 1. User story

- Là **khách hàng**, tôi xem danh sách đơn xin làm chủ sân của mình, để biết từng đơn đang ở trạng thái nào.
- Là **khách hàng**, tôi mở chi tiết 1 đơn, để xem lại thông tin, ảnh giấy tờ và lý do bị từ chối trước khi nộp lại.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Có 2 đơn | An gửi đơn 1 lúc 08:00 ngày 1, bị từ chối. Gửi đơn 2 lúc 09:00 ngày 3 | Danh sách có 2 đơn: đơn 2 (chờ duyệt) đứng trước, đơn 1 (bị từ chối) đứng sau |
| Xem lý do từ chối | An mở đơn 1 | Thấy đủ thông tin đã gửi và lý do "Ảnh CCCD bị mờ" |
| Xem ảnh sau 10 phút | An mở đơn 1 lúc 10:00, bấm ảnh CCCD mặt trước lúc 10:10 | Ảnh mở được, vì link mới được lấy lúc 10:10 |
| Chưa có đơn | Bình chưa gửi đơn nào, mở danh sách | Danh sách rỗng, tổng 0, không báo lỗi |
| Xem đơn người khác | Bình mở chi tiết đơn 1 của An | Báo M3 |

## 3. Thông tin của đơn khi xem

| Trường | Ý nghĩa | Ví dụ | Có ở danh sách | Có ở chi tiết | Dev / QC |
| --- | --- | --- | --- | --- | --- |
| Mã đơn | Dùng để mở chi tiết | 1 mã cho mỗi đơn | Có | Có | [ ] Dev [ ] QC |
| Tên kinh doanh | Như lúc gửi đơn | Sân cầu lông An Phú | Có | Có | [ ] Dev [ ] QC |
| Trạng thái | 1 trong 4 trạng thái ở mục 4 | Bị từ chối | Có | Có | [ ] Dev [ ] QC |
| Thời điểm gửi | Lúc hệ thống nhận đơn | 08:00 ngày 1 | Có | Có | [ ] Dev [ ] QC |
| Thời điểm có kết quả | Lúc admin duyệt hoặc từ chối. Trống nếu chờ duyệt hoặc đã hủy | 14:00 ngày 2 | Có | Có | [ ] Dev [ ] QC |
| Lý do từ chối | Admin ghi khi từ chối. Trống với các trạng thái khác | Ảnh CCCD bị mờ | Không | Có | [ ] Dev [ ] QC |
| Người đại diện, số điện thoại | Như lúc gửi đơn | Nguyễn Văn An, 0912345678 | Không | Có | [ ] Dev [ ] QC |
| Mã số thuế, số giấy phép, ghi chú | Như lúc gửi đơn. Trống nếu khách không nhập | 0101234567 | Không | Có | [ ] Dev [ ] QC |
| Link ảnh CCCD mặt trước, mặt sau | Link riêng tư, hạn 5 phút | 2 link | Không | Có | [ ] Dev [ ] QC |
| Link ảnh giấy phép | Link riêng tư, hạn 5 phút. Trống nếu đơn không có giấy phép | 1 link | Không | Có | [ ] Dev [ ] QC |

## 4. Trạng thái

Không áp dụng. US này chỉ xem, không đổi trạng thái đơn. 4 trạng thái chờ duyệt, đã duyệt, bị từ chối, đã hủy theo mục 4 của US-IDENTITY-004.

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được xem** | | | |
| R1 | Phải đăng nhập và có quyền gửi đơn xin làm chủ sân. Người đã là chủ sân vẫn có quyền này nên vẫn xem được (ADR-009) | Chưa đăng nhập: M1. Tài khoản chỉ có vai trò admin: M2 | [ ] Dev [ ] QC |
| R2 | Mỗi người chỉ xem được đơn của mình. Mở đơn của người khác báo giống hệt đơn không tồn tại, để không lộ đơn đó có thật | Bình mở đơn của An: M3. Bình mở mã đơn không có: M3 | [ ] Dev [ ] QC |
| **Danh sách** | | | |
| R3 | Danh sách có đơn ở cả 4 trạng thái, đơn gửi sau đứng trước | Đơn 1 ngày 1, đơn 2 ngày 3: đơn 2 đứng trước | [ ] Dev [ ] QC |
| R4 | Phân trang: mặc định 10, tối đa 100 đơn mỗi trang. Danh sách cho biết tổng số đơn | Có 12 đơn: tổng 12, trang 1 có 10, trang 2 có 2 | [ ] Dev [ ] QC |
| R5 | Chưa có đơn nào thì danh sách rỗng, không báo lỗi | Bình chưa gửi đơn: tổng 0 | [ ] Dev [ ] QC |
| R6 | Danh sách chỉ có các trường ghi "Có" ở cột danh sách của mục 3, không có link ảnh và lý do từ chối | 2 đơn trong danh sách: 0 link ảnh | [ ] Dev [ ] QC |
| **Chi tiết** | | | |
| R7 | Chi tiết có đủ các trường ở mục 3, hiện đầy đủ, không che số | Mã số thuế hiện 0101234567, không phải 010****567 | [ ] Dev [ ] QC |
| R8 | Đơn bị từ chối có lý do và thời điểm có kết quả. Đơn đã duyệt chỉ có thời điểm có kết quả. Đơn chờ duyệt, đã hủy không có cả hai | Đơn 1 bị từ chối 14:00 ngày 2: có lý do và 14:00 ngày 2 | [ ] Dev [ ] QC |
| **Ảnh giấy tờ** | | | |
| R9 | Mỗi lần xem chi tiết, hệ thống tạo link mới cho từng ảnh của đơn. Mỗi link dùng được trong 5 phút | Tạo lúc 10:00:00: mở lúc 10:04:59 được, lúc 10:05:01 không được | [ ] Dev [ ] QC |
| R10 | Khi khách bấm vào 1 ảnh, màn hình gọi lại phần xem chi tiết để lấy link mới rồi mở ảnh đó. Không có chức năng xin link riêng | Mở đơn 10:00, bấm ảnh 10:10: link tạo lúc 10:10 | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền gửi đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Mở chi tiết đơn không tồn tại hoặc của người khác (R2) | Không tìm thấy đơn xin làm chủ sân. | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đơn của tôi | Khách hàng | Danh sách đơn. Danh sách rỗng thì hiện "Bạn chưa có đơn nào." và nút Đăng ký làm chủ sân | Chưa có |
| Chi tiết đơn | Khách hàng | Thông tin đơn, trạng thái, lý do từ chối. Mỗi ảnh là 1 ô có tên giấy tờ, bấm vào mới tải ảnh (R10). Đơn bị từ chối hoặc đã hủy có nút Nộp lại | Chưa có |
| Đăng ký làm chủ sân, khi nộp lại | Khách hàng | Lấy đơn đầu tiên trong danh sách, mở chi tiết để điền sẵn thông tin chữ (US-IDENTITY-004) | Chưa có |

## 8. Tiêu chí nghiệm thu

Khi US-IDENTITY-006, 008, 009 chưa xong, đơn đã hủy, đã duyệt, bị từ chối được tạo sẵn trong test tự động.

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Chưa đăng nhập mà mở danh sách, rồi mở chi tiết: cả 2 báo M1. Tài khoản chỉ có vai trò admin làm như vậy: cả 2 báo M2 | R1 | [ ] Dev [ ] QC |
| AC-02 | Bình là chủ sân, mở danh sách: thấy đơn đã duyệt của mình, mở chi tiết được | R1, R8 | [ ] Dev [ ] QC |
| AC-03 | An có 2 đơn, Bình có 1 đơn. An mở danh sách: thấy đúng 2 đơn của An. Bình mở chi tiết đơn của An, rồi mở một mã đơn không tồn tại: cả 2 báo M3 giống nhau | R2 | [ ] Dev [ ] QC |
| AC-04 | An có 4 đơn: đã hủy, bị từ chối, bị từ chối, chờ duyệt, gửi lần lượt ngày 1 đến ngày 4. Danh sách có đủ 4 đơn, đứng đầu là đơn ngày 4, cuối là đơn ngày 1 | R3 | [ ] Dev [ ] QC |
| AC-05 | An có 12 đơn: tổng 12, trang 1 có 10, trang 2 có 2, trang 3 rỗng. Có 101 đơn, xin 200 mỗi trang: trang 1 có 100 | R4 | [ ] Dev [ ] QC |
| AC-06 | Người chưa gửi đơn nào mở danh sách: danh sách rỗng, tổng 0, không báo lỗi | R5 | [ ] Dev [ ] QC |
| AC-07 | Mở danh sách có 2 đơn: mỗi đơn có mã đơn, tên kinh doanh, trạng thái, thời điểm gửi, thời điểm có kết quả. Không có link ảnh, số điện thoại, mã số thuế, lý do từ chối | R6 | [ ] Dev [ ] QC |
| AC-08 | Mở chi tiết đơn có đủ mọi trường: thông tin đúng như lúc gửi, có 3 link ảnh. Mở chi tiết đơn chỉ có thông tin bắt buộc: mã số thuế, số giấy phép, ghi chú trống, có 2 link ảnh | R7, R9 | [ ] Dev [ ] QC |
| AC-09 | Mở chi tiết đơn bị từ chối: có lý do và thời điểm có kết quả. Đơn đã duyệt: có thời điểm có kết quả, không có lý do. Đơn chờ duyệt và đơn đã hủy: không có cả hai | R8 | [ ] Dev [ ] QC |
| AC-10 | Mở chi tiết đơn, mở link CCCD mặt trước ngay: thấy đúng ảnh đã tải. Chờ hơn 5 phút, mở lại link đó bằng trình duyệt ẩn danh: không xem được | R9 | [ ] Dev [ ] QC |
| AC-11 | Mở chi tiết đơn, chờ 10 phút, xem chi tiết lần nữa: nhận link mới, mở được ảnh | R9, R10 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm vào ảnh 2 lần liền | Lấy link 2 lần, cả 2 link đều dùng được trong 5 phút. Đơn không đổi | [ ] Dev [ ] QC |
| Admin duyệt hoặc từ chối đúng lúc khách đang xem | Màn hình không tự cập nhật. Khách tải lại trang thì thấy trạng thái mới | [ ] Dev [ ] QC |
| 2 thiết bị cùng xem 1 đơn | Cả 2 xem được, mỗi bên có link riêng | [ ] Dev [ ] QC |
| Khách gửi link ảnh cho người khác trong 5 phút | Người đó xem được cho tới khi link hết hạn. Chấp nhận, vì chính chủ đơn gửi | [ ] Dev [ ] QC |
| Nơi lưu ảnh đang lỗi | Vẫn xem được thông tin chữ của đơn. Ảnh không mở được, màn hình báo không tải được ảnh và cho bấm lại | [ ] Dev [ ] QC |
| Đơn đã bị xóa khỏi hệ thống (chưa có chức năng xóa đơn) | Không có trong danh sách, không tính vào tổng. Mở chi tiết: M3 | [ ] Dev [ ] QC |
| Tài khoản bị khóa khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau khi khóa. Link đã lấy vẫn dùng được cho tới hết 5 phút | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Gửi đơn, nộp lại: US-IDENTITY-004. Hủy đơn: US-IDENTITY-006.
- Admin xem đơn: US-IDENTITY-007, dùng lại cách tạo link ảnh có hạn của US này.
- Lọc, tìm kiếm trong danh sách đơn của mình.
- Tự cập nhật trạng thái khi đang mở trang, thông báo trong ứng dụng.
- Hiện tên admin đã duyệt hoặc từ chối, hiện thời điểm hủy đơn.
- Tải ảnh về máy, sửa hoặc thay ảnh của đơn đã gửi.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Khách xem đơn gần nhất hay toàn bộ? | Toàn bộ đơn của mình. 2 chức năng: danh sách và chi tiết 1 đơn | 2026-12-25 |
| D2 | Link ảnh lấy lúc nào? | Khách bấm vào ảnh mới lấy link, bằng cách gọi lại phần xem chi tiết. Không làm chức năng xin link riêng | 2026-12-25 |
| D3 | Chưa có đơn nào thì sao? | Danh sách rỗng, không báo lỗi. Màn hình hiện nút Đăng ký làm chủ sân | 2026-12-25 |
| D4 | Link ảnh có hạn bao lâu? | 5 phút, giống D6 của US-IDENTITY-003 | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng xem đơn |

## Flow

### API 1: Danh sách đơn của tôi

```text
Khách                 API RallyHub                             Database
  |                        |                                          |
  |--- page, pageSize ---->|                                          |
  |                        |                                          |
  |                        |-- 1. Đăng nhập, có quyền?                |
  |<-- M1, M2 -------------|   không                                  |
  |                        |                                          |
  |                        |--- 2. đơn của chính khách, mới trước --->|
  |                        |<-- 1 trang đơn + tổng số ----------------|
  |<-- danh sách + tổng ---|   đủ 4 trạng thái, không có link ảnh     |
  |                        |   chưa có đơn: danh sách rỗng, tổng 0    |
  |                        |                                          |
```

### API 2: Chi tiết 1 đơn

```text
Khách                 API RallyHub                             Database
  |                        |                                          |
  |--- mã đơn ------------>|                                          |
  |                        |                                          |
  |                        |-- 1. Đăng nhập, có quyền?                |
  |<-- M1, M2 -------------|   không                                  |
  |                        |                                          |
  |                        |--- 2. tìm theo mã đơn VÀ người xem ----->|
  |                        |<-- đơn, hoặc không có -------------------|
  |<-- M3 -----------------|   không có, hoặc của người khác          |
  |                        |                                          |
  |                        |-- 3. Tạo link mới cho từng ảnh,          |
  |                        |      hạn 5 phút                          |
  |<-- thông tin + link ---|   bị từ chối thì có thêm lý do           |
  |                        |                                          |
  |(bấm vào 1 ảnh)         |                                          |
  |--- mã đơn, gọi lại --->|                                          |
  |                        |-- 4. Chạy lại bước 1 đến 3               |
  |<-- link mới -----------|                                          |
  |                        |                                          |
  |(mở link: ảnh tải thẳng |                                          |
  | từ Cloudinary)         |                                          |
  |                        |                                          |
```

Hai điểm cần nhớ ở API 2:

- Bước 2 tìm bằng cả mã đơn và người xem trong một câu query. Đơn của người khác và đơn không tồn tại đều ra "không có", nên cùng báo M3 (R2).
- Bước 4 gọi lại vì link chỉ có hạn 5 phút. Mở đơn lúc 10:00, bấm ảnh lúc 10:10 thì link cũ đã hết hạn (R10). Không có API xin link riêng (D2).
