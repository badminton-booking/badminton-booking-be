---
id: US-IDENTITY-007
title: Admin xem đơn xin làm chủ sân
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-004, US-IDENTITY-005]
touches_db: true
updated: 2026-12-25
---

# US-IDENTITY-007: Admin xem đơn xin làm chủ sân

## 1. User story

- Là **admin**, tôi xem danh sách đơn đang chờ duyệt theo thứ tự gửi, để xét đơn gửi trước trước.
- Là **admin**, tôi tìm đơn theo tên kinh doanh, số điện thoại hoặc email, để trả lời khi khách gọi hỏi.
- Là **admin**, tôi mở chi tiết 1 đơn, xem ảnh giấy tờ và cảnh báo trùng, để quyết định duyệt hay từ chối.
- Là **khách hàng đã hủy đơn**, tôi muốn admin không mở được ảnh giấy tờ của đơn đó nữa, để giấy tờ của tôi được giữ kín.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Mở danh sách | An gửi đơn 08:00, Bình gửi đơn 09:00, cả 2 chờ duyệt. Chi có 1 đơn bị từ chối | Thấy 2 đơn: An đứng trước, Bình đứng sau. Tổng 2 |
| Khách gọi hỏi | Admin chọn "Tất cả", tìm "0912345678" | Thấy 2 đơn của An: đơn mới chờ duyệt đứng trước, đơn cũ bị từ chối đứng sau |
| Đơn trùng mã số thuế | Đơn của An và đơn của Bình cùng chờ duyệt, cùng mã 0101234567. Admin mở đơn của An | Chi tiết báo trùng mã số thuế với đơn của Bình (chờ duyệt) |
| Đơn đã hủy | An hủy đơn 1 lúc 08:10. Admin mở đơn 1 lúc 08:20 | Thấy thông tin chữ, 0 link ảnh |
| Khách xem trang admin | An (khách hàng) mở danh sách của admin | Báo M2 |

## 3. Thông tin của đơn khi admin xem

| Trường | Ý nghĩa | Ví dụ | Có ở danh sách | Có ở chi tiết | Dev / QC |
| --- | --- | --- | --- | --- | --- |
| Mã đơn | Dùng để mở chi tiết | 1 mã cho mỗi đơn | Có | Có | [ ] Dev [ ] QC |
| Tên kinh doanh | Như lúc gửi đơn | Sân cầu lông An Phú | Có | Có | [ ] Dev [ ] QC |
| Số điện thoại | Như lúc gửi đơn | 0912345678 | Có | Có | [ ] Dev [ ] QC |
| Email tài khoản | Email của tài khoản gửi đơn | an@gmail.com | Có | Có | [ ] Dev [ ] QC |
| Trạng thái | Chờ duyệt, đã duyệt, bị từ chối, đã hủy | Chờ duyệt | Có | Có | [ ] Dev [ ] QC |
| Thời điểm gửi | Lúc hệ thống nhận đơn | 08:00 ngày 1 | Có | Có | [ ] Dev [ ] QC |
| Thời điểm có kết quả | Lúc admin duyệt hoặc từ chối. Trống nếu chờ duyệt hoặc đã hủy | 14:00 ngày 2 | Có | Có | [ ] Dev [ ] QC |
| Người đại diện | Như lúc gửi đơn | Nguyễn Văn An | Không | Có | [ ] Dev [ ] QC |
| Mã số thuế, số giấy phép, ghi chú | Như lúc gửi đơn. Trống nếu khách không nhập | 0101234567 | Không | Có | [ ] Dev [ ] QC |
| Thời điểm đồng ý | Lúc khách đồng ý xử lý dữ liệu cá nhân | 08:00 ngày 1 | Không | Có | [ ] Dev [ ] QC |
| Tài khoản bị khóa | Tài khoản gửi đơn có đang bị khóa không | Không bị khóa | Không | Có | [ ] Dev [ ] QC |
| Đơn trùng | Các đơn của người khác trùng mã số thuế hoặc số giấy phép (R10). Trống nếu không trùng | Trùng mã số thuế với đơn của Bình | Không | Có | [ ] Dev [ ] QC |
| Người xử lý | Tên admin đã duyệt hoặc từ chối. Trống nếu chờ duyệt hoặc đã hủy | Lê Thị Dung | Không | Có | [ ] Dev [ ] QC |
| Lý do từ chối | Trống với các trạng thái khác | Ảnh CCCD bị mờ | Không | Có | [ ] Dev [ ] QC |
| Link ảnh CCCD mặt trước, mặt sau | Link riêng tư, hạn 5 phút. Trống nếu đơn đã hủy | 2 link | Không | Có | [ ] Dev [ ] QC |
| Link ảnh giấy phép | Link riêng tư, hạn 5 phút. Trống nếu đơn không có giấy phép hoặc đã hủy | 1 link | Không | Có | [ ] Dev [ ] QC |

## 4. Trạng thái

Không áp dụng. US này chỉ xem, không đổi trạng thái đơn. 4 trạng thái theo mục 4 của US-IDENTITY-004.

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được xem** | | | |
| R1 | Phải đăng nhập và có quyền duyệt đơn xin làm chủ sân. Vai trò admin có quyền này. Khách hàng, chủ sân, nhân viên sân không có | Chưa đăng nhập: M1. Chủ sân: M2 | [ ] Dev [ ] QC |
| R2 | Admin xem được đơn của mọi người, ở cả 4 trạng thái | An có 2 đơn, Bình có 1 đơn: chọn "Tất cả" thấy 3 đơn | [ ] Dev [ ] QC |
| **Danh sách** | | | |
| R3 | Lọc theo 1 trong 4 trạng thái, hoặc "Tất cả". Không chọn thì lấy đơn chờ duyệt | Có 2 đơn chờ duyệt, 1 bị từ chối: không chọn gì thấy 2 đơn | [ ] Dev [ ] QC |
| R4 | Lọc chờ duyệt: đơn gửi trước đứng trước. Các lựa chọn khác, kể cả "Tất cả": đơn gửi sau đứng trước | Chờ duyệt: 08:00 rồi 09:00. Bị từ chối: 09:00 rồi 08:00 | [ ] Dev [ ] QC |
| R5 | Phân trang: mặc định 10, tối đa 100 đơn mỗi trang. Danh sách cho biết tổng số đơn khớp bộ lọc và từ khóa. Không có đơn nào khớp thì danh sách rỗng, không báo lỗi | 25 đơn chờ duyệt: tổng 25, trang 1 có 10, trang 3 có 5 | [ ] Dev [ ] QC |
| R6 | Danh sách chỉ có các trường ghi "Có" ở cột danh sách của mục 3 | 10 đơn trong danh sách: 0 link ảnh, 0 mã số thuế | [ ] Dev [ ] QC |
| **Tìm kiếm** | | | |
| R7 | 1 ô tìm kiếm. Đơn khớp khi tên kinh doanh, số điện thoại hoặc email tài khoản có chứa từ khóa. Không phân biệt chữ hoa, chữ thường và dấu tiếng Việt, kể cả chữ đ | "an phu", "AN PHÚ" đều thấy "Sân cầu lông An Phú". "345678" thấy 0912345678 | [ ] Dev [ ] QC |
| R8 | Tìm trong trạng thái đang lọc | Đơn của An bị từ chối: lọc chờ duyệt, tìm "0912345678" thấy 0 đơn. Chọn "Tất cả" thấy 1 đơn | [ ] Dev [ ] QC |
| R9 | Từ khóa bỏ khoảng trắng hai đầu, tối đa 100 ký tự. Để trống thì không lọc theo từ khóa | "   ": như không tìm. 101 ký tự: M4 | [ ] Dev [ ] QC |
| **Chi tiết** | | | |
| R10 | Đơn chờ duyệt: hiện mọi đơn chờ duyệt hoặc đã duyệt của người khác có cùng mã số thuế hoặc cùng số giấy phép. Mỗi đơn trùng có mã đơn, tên kinh doanh, trạng thái và trường bị trùng. Đơn ở trạng thái khác không hiện phần này | Đơn của An trùng mã số thuế với 1 đơn chờ duyệt và 1 đơn bị từ chối của người khác: hiện 1 đơn trùng | [ ] Dev [ ] QC |
| R11 | Chi tiết có đủ các trường ở mục 3, hiện đầy đủ, không che số, để admin đối chiếu với ảnh | Mã số thuế hiện 0101234567, không phải 010****567 | [ ] Dev [ ] QC |
| R12 | Đơn lưu admin đã duyệt hoặc từ chối. Chỉ admin thấy tên người xử lý, khách không thấy (US-IDENTITY-005). US-IDENTITY-008, US-IDENTITY-009 ghi thông tin này | Dung từ chối đơn 1 lúc 14:00: chi tiết hiện "Lê Thị Dung", 14:00 | [ ] Dev [ ] QC |
| **Ảnh giấy tờ** | | | |
| R13 | Mỗi lần xem chi tiết, hệ thống tạo link mới cho từng ảnh của đơn. Mỗi link dùng được trong 5 phút. Bấm vào ảnh thì màn hình gọi lại phần xem chi tiết để lấy link mới, như R10 của US-IDENTITY-005 | Tạo lúc 10:00:00: mở lúc 10:04:59 được, lúc 10:05:01 không được | [ ] Dev [ ] QC |
| R14 | Đơn đã hủy không có link ảnh. Thông tin chữ vẫn hiện | Đơn đã hủy có 3 ảnh: 0 link | [ ] Dev [ ] QC |
| **Nhật ký** | | | |
| R15 | Mỗi lần admin xem được chi tiết đơn, nhật ký hệ thống ghi admin nào, đơn nào, lúc nào. Nhật ký không ghi link ảnh và từ khóa tìm kiếm | Dung mở đơn 1 hai lần: 2 dòng nhật ký, 0 link ảnh | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền duyệt đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Mở chi tiết đơn không tồn tại | Không tìm thấy đơn xin làm chủ sân. (cùng câu M3 của US-IDENTITY-005) | [ ] Dev [ ] QC |
| M4 | Từ khóa dài quá 100 ký tự | Từ khóa tìm kiếm tối đa 100 ký tự. (câu đã có) | [ ] Dev [ ] QC |
| M5 | Lọc theo trạng thái không có trong R3 | Yêu cầu không hợp lệ. (câu đã có) | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đơn xin làm chủ sân | Admin | Bộ lọc trạng thái (mở lên là Chờ duyệt), ô tìm kiếm, danh sách, tổng số đơn | Chưa có |
| Chi tiết đơn (admin) | Admin | Thông tin đơn, cảnh báo đơn trùng, bấm vào mở đơn trùng đó. Mỗi ảnh là 1 ô có tên giấy tờ, bấm vào mới tải ảnh. Đơn đã hủy thay ô ảnh bằng câu "Khách đã hủy đơn, không xem được ảnh." Nút Duyệt, Từ chối thuộc US-IDENTITY-008, US-IDENTITY-009 | Chưa có |

## 8. Tiêu chí nghiệm thu

Khi US-IDENTITY-006, 008, 009 chưa xong, đơn đã hủy, đã duyệt, bị từ chối được tạo sẵn trong test tự động.

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Chưa đăng nhập mà mở danh sách, rồi mở chi tiết: cả 2 báo M1. Khách hàng, chủ sân, nhân viên sân làm như vậy: tất cả báo M2, kể cả khi mở đơn của chính mình | R1 | [ ] Dev [ ] QC |
| AC-02 | Có 2 đơn chờ duyệt, 1 đã duyệt, 1 bị từ chối, 1 đã hủy, của 5 người. Không chọn lọc: thấy 2 đơn. Lọc lần lượt 3 trạng thái còn lại: mỗi lần 1 đơn. "Tất cả": 5 đơn | R2, R3 | [ ] Dev [ ] QC |
| AC-03 | Lọc với trạng thái "đang xử lý" (không có thật): M5 | R3 | [ ] Dev [ ] QC |
| AC-04 | 3 đơn chờ duyệt gửi lúc 08:00, 09:00, 10:00: thứ tự 08:00, 09:00, 10:00. 3 đơn bị từ chối gửi cùng các giờ đó: thứ tự 10:00, 09:00, 08:00. "Tất cả": đơn 10:00 đứng trước đơn 08:00 | R4 | [ ] Dev [ ] QC |
| AC-05 | 25 đơn chờ duyệt: tổng 25, trang 1 có 10, trang 3 có 5, trang 4 rỗng. Có 101 đơn, xin 200 mỗi trang: trang 1 có 100. Không có đơn nào: danh sách rỗng, tổng 0, không báo lỗi | R5 | [ ] Dev [ ] QC |
| AC-06 | Mở danh sách: mỗi đơn có đủ 7 trường ghi "Có" ở cột danh sách của mục 3. Không có link ảnh, mã số thuế, số giấy phép, lý do từ chối | R6 | [ ] Dev [ ] QC |
| AC-07 | Đơn của An: "Sân cầu lông An Phú", 0912345678, an@gmail.com. Đơn của Đạt: "Sân Đại Đồng". Tìm lần lượt "AN PHÚ", "an phu", "345678", "an@gmail": cả 4 thấy đơn của An. Tìm "dai dong", "đại đồng": cả 2 thấy đơn của Đạt. Tìm "xyz": 0 đơn, không báo lỗi | R7 | [ ] Dev [ ] QC |
| AC-08 | An có 1 đơn bị từ chối và 1 đơn chờ duyệt. Tìm "0912345678" khi lọc chờ duyệt: 1 đơn, tổng 1. Chọn "Tất cả": 2 đơn, tổng 2 | R5, R8 | [ ] Dev [ ] QC |
| AC-09 | Tìm "   ": kết quả như không tìm. Tìm "  an phú  ": như tìm "an phú". Từ khóa 101 ký tự: M4 | R9 | [ ] Dev [ ] QC |
| AC-10 | Đơn chờ duyệt của An có mã số thuế 0101234567, giấy phép 41A8012345. Bình có đơn chờ duyệt cùng mã số thuế, Chi có đơn đã duyệt cùng giấy phép, Dũng có đơn bị từ chối cùng mã số thuế. Mở đơn của An: thấy 2 đơn trùng, của Bình (mã số thuế) và của Chi (số giấy phép) | R10 | [ ] Dev [ ] QC |
| AC-11 | Mở đơn chờ duyệt không có mã số thuế và giấy phép, khi có đơn khác cũng không có: không có đơn trùng. Mở đơn bị từ chối của An có mã trùng đơn của Bình: không hiện phần đơn trùng | R10 | [ ] Dev [ ] QC |
| AC-12 | Mở chi tiết đơn có đủ mọi trường: thông tin đúng như lúc khách gửi, không che số, có 3 link ảnh. Khóa tài khoản gửi đơn, mở lại: hiện tài khoản bị khóa | R11, R13 | [ ] Dev [ ] QC |
| AC-13 | Mở đơn bị từ chối: có tên admin xử lý, thời điểm có kết quả, lý do. Đơn đã duyệt: có tên admin và thời điểm, không có lý do. Đơn chờ duyệt, đã hủy: không có cả 3. Khách mở đơn bị từ chối của mình (US-IDENTITY-005): không thấy tên admin | R12 | [ ] Dev [ ] QC |
| AC-14 | Mở chi tiết đơn, mở link CCCD mặt trước ngay: thấy đúng ảnh khách đã tải. Chờ hơn 5 phút, mở lại link đó bằng trình duyệt ẩn danh: không xem được. Xem chi tiết lần nữa: nhận link mới, mở được | R13 | [ ] Dev [ ] QC |
| AC-15 | Khách hủy đơn có 3 ảnh, admin mở chi tiết: thấy đủ thông tin chữ, 0 link ảnh. Khách mở đơn đó: vẫn xem được ảnh của mình | R14 | [ ] Dev [ ] QC |
| AC-16 | Admin mở chi tiết 1 đơn 2 lần, tìm "0912345678" 1 lần: nhật ký có 2 dòng ghi đúng admin, mã đơn, thời điểm. Tìm trong nhật ký: không có link ảnh, không có "0912345678" | R15 | [ ] Dev [ ] QC |
| AC-17 | Mở chi tiết với mã đơn không tồn tại: M3, nhật ký không có dòng xem đơn mới | R15 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm mở đơn hoặc bấm ảnh 2 lần liền | Lấy link 2 lần, cả 2 link dùng được trong 5 phút, nhật ký có 2 dòng. Đơn không đổi | [ ] Dev [ ] QC |
| 2 admin cùng mở 1 đơn | Cả 2 xem được. Xem đơn không giữ chỗ, không chặn admin kia. Cùng duyệt hoặc từ chối: xử lý ở US-IDENTITY-008, US-IDENTITY-009 | [ ] Dev [ ] QC |
| Khách hủy đơn khi admin đang xem | Link đã lấy vẫn dùng được tới hết 5 phút. Admin mở lại chi tiết: không còn link ảnh | [ ] Dev [ ] QC |
| Khách gửi đơn mới khi admin đang chuyển trang | Lọc chờ duyệt: đơn mới nằm cuối nên các trang trước không đổi. Lựa chọn khác: 1 đơn có thể hiện lại ở trang sau | [ ] Dev [ ] QC |
| 1 đơn vừa được xử lý khi admin đang chuyển trang | Các đơn sau dồn lên 1 chỗ, admin có thể sót 1 đơn ở trang sau. Tải lại danh sách thì thấy đủ | [ ] Dev [ ] QC |
| Tài khoản gửi đơn bị khóa | Đơn vẫn có trong danh sách. Chi tiết hiện tài khoản bị khóa. Duyệt được hay không: US-IDENTITY-008 quyết | [ ] Dev [ ] QC |
| Nơi lưu ảnh đang lỗi | Vẫn xem được thông tin chữ. Ảnh không mở được, màn hình báo không tải được ảnh và cho bấm lại | [ ] Dev [ ] QC |
| Đơn đã bị xóa khỏi hệ thống (chưa có chức năng xóa đơn) | Không có trong danh sách, không tính vào tổng và đơn trùng. Mở chi tiết: M3 | [ ] Dev [ ] QC |
| Admin bị khóa hoặc bị gỡ quyền khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau. Link đã lấy vẫn dùng được tới hết 5 phút | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Duyệt đơn: US-IDENTITY-008. Từ chối đơn: US-IDENTITY-009.
- Sửa đơn, hủy đơn thay khách, giao đơn cho 1 admin cụ thể.
- Báo cho admin khi có đơn mới, đếm số đơn chờ duyệt trên trang chủ admin.
- Lọc theo ngày gửi, theo admin xử lý. Tìm theo mã số thuế, số giấy phép.
- Xuất danh sách ra tệp, tải ảnh về máy.
- Màn hình xem nhật ký. Nhật ký xem trong nhật ký hệ thống.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Mở danh sách thấy gì trước? | Đơn chờ duyệt, đơn gửi trước đứng trước. Các trạng thái khác: đơn mới đứng trước | 2026-12-25 |
| D2 | Có tìm kiếm không? | Có, 1 ô, theo tên kinh doanh, số điện thoại, email tài khoản | 2026-12-25 |
| D3 | Có báo cho admin khi trùng mã số thuế, số giấy phép không? | Có, ở chi tiết đơn, ghi rõ trùng đơn nào, tính cả đơn chờ duyệt và đã duyệt | 2026-12-25 |
| D4 | Admin có xem được ảnh của đơn đã hủy không? | Không. Chỉ thấy thông tin chữ | 2026-12-25 |
| D5 | Có lưu và hiện admin đã xử lý đơn không? | Có, chỉ admin thấy. US này thêm chỗ lưu và hiện, US-IDENTITY-008, US-IDENTITY-009 ghi | 2026-12-25 |
| D6 | Admin xem ảnh bằng cách nào? | Link hạn 5 phút, lấy mới mỗi lần xem chi tiết, giống US-IDENTITY-005 | 2026-12-25 |
| D7 | Gõ không dấu có tìm được tên có dấu không? | Có. Không phân biệt dấu, kể cả chữ đ | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng xem đơn |

## Flow

### API 1: Danh sách đơn

```text
Admin                 API RallyHub                               Database
  |                        |                                            |
  |--- lọc, từ khóa ------>|                                            |
  |    page, pageSize      |                                            |
  |                        |                                            |
  |                        |-- 1. Đăng nhập, có quyền duyệt đơn?        |
  |<-- M1, M2 -------------|   không                                    |
  |                        |                                            |
  |                        |-- 2. Từ khóa, trạng thái hợp lệ?           |
  |<-- M4, M5 -------------|   không                                    |
  |                        |                                            |
  |                        |-- 3. Không chọn trạng thái: lấy chờ duyệt  |
  |                        |      Chờ duyệt: gửi trước đứng trước       |
  |                        |      Còn lại: gửi sau đứng trước           |
  |                        |                                            |
  |                        |--- 4. lọc, tìm theo tên, SĐT, email ------>|
  |                        |<-- 1 trang đơn + tổng số ------------------|
  |<-- danh sách + tổng ---|   không có link ảnh, không có mã số thuế   |
  |                        |                                            |
```

### API 2: Chi tiết 1 đơn

```text
Admin                 API RallyHub                               Database
  |                        |                                            |
  |--- mã đơn ------------>|                                            |
  |                        |                                            |
  |                        |-- 1. Đăng nhập, có quyền duyệt đơn?        |
  |<-- M1, M2 -------------|   không                                    |
  |                        |                                            |
  |                        |--- 2. tìm theo mã đơn, của ai cũng được -->|
  |                        |<-- đơn, hoặc không có ---------------------|
  |<-- M3 -----------------|   không có: không ghi nhật ký              |
  |                        |                                            |
  |                        |--- 3. đơn chờ duyệt: tìm đơn trùng ------->|
  |                        |      mã số thuế, số giấy phép              |
  |                        |<-- các đơn trùng của người khác -----------|
  |                        |                                            |
  |                        |-- 4. Tạo link ảnh mới, hạn 5 phút          |
  |                        |      Đơn đã hủy: không tạo link            |
  |                        |                                            |
  |                        |-- 5. Ghi nhật ký: admin nào, đơn nào,      |
  |                        |      lúc nào. Không ghi link ảnh           |
  |<-- thông tin + link ---|                                            |
  |                        |                                            |
  |(bấm vào 1 ảnh)         |                                            |
  |--- mã đơn, gọi lại --->|                                            |
  |                        |-- 6. Chạy lại bước 1 đến 5                 |
  |<-- link mới -----------|                                            |
  |                        |                                            |
```

Ba điểm khác với US-IDENTITY-005:

- Tìm đơn chỉ theo mã đơn, không kèm người xem. Bước kiểm quyền là lớp chặn duy nhất, thiếu nó thì mọi tài khoản đều xem được CCCD của người khác (R1).
- Nhật ký ghi admin nào, đơn nào, lúc nào, để biết ai đã xem giấy tờ. Không ghi link ảnh, vì link còn hạn thì ai đọc nhật ký cũng mở được ảnh (R15).
- Đơn chờ duyệt có thêm cảnh báo đơn trùng (R10). Đơn đã hủy không có link ảnh (R14).
