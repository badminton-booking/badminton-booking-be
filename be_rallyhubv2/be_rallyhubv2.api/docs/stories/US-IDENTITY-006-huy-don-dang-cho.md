---
id: US-IDENTITY-006
title: Khách hủy đơn xin làm chủ sân đang chờ duyệt
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-004]
touches_db: false
updated: 2026-12-25
---

# US-IDENTITY-006: Khách hủy đơn xin làm chủ sân đang chờ duyệt

## 1. User story

- Là **khách hàng**, tôi hủy đơn xin làm chủ sân đang chờ duyệt, để gửi lại đơn khác khi điền sai, hoặc khi tôi không muốn làm chủ sân nữa.
- Là **admin**, tôi không duyệt hay từ chối được đơn khách đã hủy, để không ai thành chủ sân ngoài ý muốn.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Hủy đơn đang chờ | An gửi đơn 1 lúc 08:00, hủy lúc 08:10 | Đơn 1 thành đã hủy |
| Gửi lại sau khi hủy | 08:15 An tải 2 ảnh CCCD mới, gửi đơn 2 | Đơn 2 chờ duyệt, đơn 1 vẫn là đã hủy |
| Bấm hủy 2 lần | An hủy đơn 1 lần nữa lúc 08:11 | Báo M4, đơn 1 vẫn là đã hủy |
| Admin duyệt trước | Admin duyệt đơn của Bình lúc 09:00, Bình bấm hủy lúc 09:01 | Báo M4, đơn vẫn là đã duyệt, Bình vẫn là chủ sân |
| Hủy đơn người khác | Bình hủy đơn của An | Báo M3, đơn của An không đổi |

## 3. Thông tin khi hủy đơn

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Mã đơn | Đơn cần hủy, lấy từ US-IDENTITY-005 | 1 mã đơn | Có | [ ] Dev [ ] QC |

## 4. Trạng thái

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chờ duyệt | Khách đã gửi đơn (US-IDENTITY-004) | Đã hủy: khách hủy đơn (R3). Các đường chuyển khác thuộc US-IDENTITY-008, US-IDENTITY-009 |
| Đã hủy | Khách hủy đơn | Không chuyển. Khách gửi đơn mới được (US-IDENTITY-004) |
| Đã duyệt, bị từ chối | Admin đã có kết quả | Không hủy được (R4) |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được hủy** | | | |
| R1 | Phải đăng nhập và có quyền gửi đơn xin làm chủ sân (ADR-009) | Chưa đăng nhập: M1. Tài khoản chỉ có vai trò admin: M2 | [ ] Dev [ ] QC |
| R2 | Mỗi người chỉ hủy được đơn của mình. Hủy đơn của người khác báo giống hệt đơn không tồn tại, dù đơn đó ở trạng thái nào | Bình hủy đơn đã duyệt của An: M3, không phải M4 | [ ] Dev [ ] QC |
| **Hủy đơn** | | | |
| R3 | Đơn chờ duyệt hủy được ngay, không cần lý do. Đơn chuyển sang đã hủy | Hủy lúc 08:10: đơn thành đã hủy | [ ] Dev [ ] QC |
| R4 | Đơn đã hủy, đã duyệt hoặc bị từ chối không hủy được, báo chung M4. Đơn không đổi | Hủy 1 đơn 2 lần: lần 2 báo M4 | [ ] Dev [ ] QC |
| R5 | Khách hủy cùng lúc admin duyệt hoặc từ chối: bên nào xong trước thì tính bên đó, bên sau không ghi đè. Đơn chỉ có 1 kết quả | Khách hủy xong trước: đơn đã hủy, khách không thành chủ sân. Admin duyệt xong trước: khách thấy M4 | [ ] Dev [ ] QC |
| **Sau khi hủy** | | | |
| R6 | Đơn đã hủy không khôi phục được. Đơn vẫn có trong danh sách và chi tiết của khách, thông tin và ảnh giữ nguyên | An có 1 đơn, hủy xong: danh sách vẫn có tổng 1 đơn | [ ] Dev [ ] QC |
| R7 | Hủy xong gửi đơn mới được ngay, theo quy tắc của US-IDENTITY-004. Ảnh của đơn đã hủy không dùng lại được | Hủy 08:10, gửi đơn mới 08:15 với 2 ảnh mới: được | [ ] Dev [ ] QC |
| R8 | Không giới hạn số lần hủy. Giới hạn 20 ảnh trong 24 giờ của US-IDENTITY-003 đã chặn việc gửi rồi hủy liên tục | Mỗi đơn cần ít nhất 2 ảnh mới, nên nhiều nhất 10 đơn với 20 ảnh | [ ] Dev [ ] QC |
| R9 | Hủy đơn không gửi email cho khách và admin | Hủy 1 đơn: 0 email | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền gửi đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Đơn không tồn tại hoặc của người khác (R2) | Không tìm thấy đơn xin làm chủ sân. (cùng câu M3 của US-IDENTITY-005) | [ ] Dev [ ] QC |
| M4 | Đơn đã hủy, đã duyệt hoặc bị từ chối (R4, R5) | Đơn không còn ở trạng thái chờ duyệt. | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Chi tiết đơn (US-IDENTITY-005) | Khách hàng | Nút Hủy đơn, chỉ hiện khi đơn chờ duyệt. Bấm vào thì hỏi lại "Bạn chắc chắn muốn hủy đơn?". Hủy xong hoặc gặp M4 thì tải lại đơn để hiện trạng thái mới | Chưa có |

## 8. Tiêu chí nghiệm thu

Khi US-IDENTITY-008, 009 chưa xong, đơn đã duyệt và bị từ chối được tạo sẵn trong test tự động.

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | An hủy đơn đang chờ duyệt, không nhập lý do: thành công. Mở chi tiết: đơn ở trạng thái đã hủy, thông tin và ảnh như lúc gửi. Hộp thư của An không có email mới | R3, R6, R9 | [ ] Dev [ ] QC |
| AC-02 | Chưa đăng nhập mà hủy đơn: M1. Tài khoản chỉ có vai trò admin hủy đơn: M2. Đơn vẫn chờ duyệt | R1 | [ ] Dev [ ] QC |
| AC-03 | Bình hủy đơn chờ duyệt của An, đơn đã duyệt của An, và một mã đơn không tồn tại: cả 3 báo M3 giống nhau. 2 đơn của An không đổi | R2 | [ ] Dev [ ] QC |
| AC-04 | Khách hủy lần lượt đơn đã hủy, đơn đã duyệt, đơn bị từ chối của mình: cả 3 báo M4. Trạng thái, thời điểm có kết quả và lý do từ chối của 3 đơn không đổi | R4 | [ ] Dev [ ] QC |
| AC-05 | Đơn đã mở để hủy nhưng chuyển sang đã duyệt trước khi thao tác hủy ghi xong: khách nhận M4, đơn vẫn là đã duyệt. Chỉ kiểm bằng test tự động | R5 | [ ] Dev [ ] QC |
| AC-06 | An hủy đơn 1, gửi đơn 2 với ảnh của đơn 1: báo ảnh giấy tờ không hợp lệ (M12 của US-IDENTITY-004). Tải 2 ảnh mới, gửi lại: thành công. Danh sách có 2 đơn: đơn 2 chờ duyệt, đơn 1 đã hủy | R6, R7 | [ ] Dev [ ] QC |
| AC-07 | An gửi rồi hủy đơn 3 lần liên tiếp, mỗi lần dùng 2 ảnh mới: cả 3 lần hủy thành công | R8 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm Hủy đơn 2 lần, hoặc 2 thiết bị cùng hủy | 1 lần thành công, lần kia báo M4. Đơn là đã hủy | [ ] Dev [ ] QC |
| Mất mạng sau khi hủy thành công, khách bấm lại | Báo M4, màn hình tải lại và hiện đã hủy | [ ] Dev [ ] QC |
| Admin đang mở đơn thì khách hủy | Admin bấm duyệt hoặc từ chối sẽ không được, xử lý ở US-IDENTITY-008, US-IDENTITY-009 theo R5 | [ ] Dev [ ] QC |
| Khách hủy nhầm | Không khôi phục được. Gửi đơn mới với ảnh mới | [ ] Dev [ ] QC |
| Đơn đã bị xóa khỏi hệ thống (chưa có chức năng xóa đơn) | Báo M3 | [ ] Dev [ ] QC |
| Tài khoản bị khóa khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau khi khóa. Đơn vẫn chờ duyệt | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Gửi đơn mới sau khi hủy: US-IDENTITY-004. Xem đơn đã hủy: US-IDENTITY-005.
- Admin duyệt, từ chối đơn: US-IDENTITY-008, US-IDENTITY-009. Admin không hủy đơn thay khách.
- Lý do hủy, thời điểm hủy.
- Khôi phục đơn đã hủy, sửa đơn đang chờ duyệt.
- Xóa đơn, xóa ảnh giấy tờ của đơn đã hủy.
- Khách đã là chủ sân muốn thôi làm chủ sân.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Hủy đơn có cần lý do không? | Không. Màn hình chỉ hỏi lại 1 lần | 2026-12-25 |
| D2 | Hủy đơn không còn chờ duyệt thì báo gì? | Báo chung M4 cho đơn đã hủy, đã duyệt, bị từ chối | 2026-12-25 |
| D3 | Khách hủy đúng lúc admin duyệt hoặc từ chối? | Bên nào xong trước thì tính bên đó, bên sau nhận M4. US-IDENTITY-008, US-IDENTITY-009 theo cùng luật | 2026-12-25 |
| D4 | Có gửi email, có hiện thời điểm hủy không? | Không | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng hủy đơn |

## Flow

```text
Khách               API RallyHub                             Database
  |                      |                                          |
  |--- mã đơn ---------->|                                          |
  |                      |                                          |
  |                      |-- 1. Đăng nhập, có quyền?                |
  |<-- M1, M2 -----------|   không                                  |
  |                      |                                          |
  |                      |--- 2. tìm theo mã đơn VÀ người hủy, ---->|
  |                      |      KHÓA đơn đó                         |
  |                      |<-- trạng thái hiện tại, hoặc không có ---|
  |<-- M3 ---------------|   không có, hoặc của người khác          |
  |                      |                                          |
  |                      |-- 3. Đơn còn chờ duyệt?                  |
  |<-- M4 ---------------|   đã hủy, đã duyệt hoặc bị từ chối       |
  |                      |                                          |
  |                      |--- 4. đổi sang đã hủy, MỞ KHÓA --------->|
  |<-- đã hủy -----------|   ảnh giữ nguyên, không gửi email        |
  |                      |                                          |
```

Vì sao khóa trước rồi mới kiểm trạng thái:

- Bước 2 tìm và khóa trong cùng một câu query, nên trạng thái ở bước 3 luôn là trạng thái mới nhất. Nếu kiểm trước rồi mới khóa, khách và admin cùng đọc thấy "chờ duyệt", bên sau ghi đè bên trước, trái R5.
- Admin duyệt xong trước: khách chờ mở khóa, đọc thấy "đã duyệt", nhận M4. Khách hủy xong trước: admin không duyệt được nữa.
- US-IDENTITY-008 và US-IDENTITY-009 cũng phải khóa đúng đơn này trước khi kiểm trạng thái. Chỉ một bên khóa thì vẫn ghi đè được.
