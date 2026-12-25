---
id: US-IDENTITY-009
title: Admin từ chối đơn xin làm chủ sân
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-007]
touches_db: false
updated: 2026-12-25
---

# US-IDENTITY-009: Admin từ chối đơn xin làm chủ sân

## 1. User story

- Là **admin**, tôi từ chối đơn chưa đạt kèm lý do, để người gửi biết cần sửa gì.
- Là **khách hàng có đơn bị từ chối**, tôi nhận email có lý do, để sửa và gửi đơn mới.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Từ chối đơn | Admin Dung từ chối đơn của An lúc 14:00, lý do "Ảnh CCCD mặt trước bị mờ" | Đơn bị từ chối, lưu lý do, người xử lý là Dung lúc 14:00. An vẫn chỉ có 1 vai trò khách hàng, nhận 1 email có lý do |
| Lý do quá ngắn | Dung nhập "mờ" (2 ký tự) | Báo M5. Đơn vẫn chờ duyệt |
| Đơn trùng mã số thuế | Đơn của An không duyệt được vì trùng mã số thuế. Dung từ chối, lý do "Mã số thuế đã được chủ sân khác sử dụng" | Đơn bị từ chối, 1 email |
| Khách đã hủy đơn | An hủy đơn lúc 13:59, Dung bấm từ chối lúc 14:00 | Báo M4. Đơn vẫn là đã hủy, 0 email |
| Nộp lại | An đọc lý do, tải 2 ảnh CCCD mới, gửi đơn 2 lúc 14:30 | Đơn 2 chờ duyệt. Đơn 1 vẫn là bị từ chối, giữ nguyên lý do |

## 3. Thông tin khi từ chối đơn

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Mã đơn | Đơn cần từ chối, lấy từ US-IDENTITY-007 | 1 mã đơn | Có | [ ] Dev [ ] QC |
| Lý do từ chối | Admin tự gõ, khách đọc được | Ảnh CCCD mặt trước bị mờ | Có | [ ] Dev [ ] QC |
| Người xử lý | Admin đang đăng nhập | Lê Thị Dung | Có (hệ thống tạo) | [ ] Dev [ ] QC |
| Thời điểm có kết quả | Giờ hệ thống lúc từ chối | 14:00 ngày 2 | Có (hệ thống tạo) | [ ] Dev [ ] QC |

## 4. Trạng thái

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chờ duyệt | Khách đã gửi đơn (US-IDENTITY-004) | Bị từ chối: admin từ chối (R7). Các đường chuyển khác thuộc US-IDENTITY-006, US-IDENTITY-008 |
| Bị từ chối | Admin từ chối đơn | Không chuyển (R12). Khách gửi đơn mới được (US-IDENTITY-004) |
| Đã duyệt, đã hủy | Admin đã duyệt, hoặc khách đã hủy | Không từ chối được (R4) |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được từ chối** | | | |
| R1 | Phải đăng nhập và có quyền duyệt đơn xin làm chủ sân. Vai trò admin có quyền này. Khách hàng, chủ sân, nhân viên sân không có | Chưa đăng nhập: M1. Chủ sân: M2 | [ ] Dev [ ] QC |
| **Lý do** | | | |
| R2 | Bắt buộc có lý do. Bỏ khoảng trắng hai đầu, còn 10 đến 1.000 ký tự | "  Ảnh CCCD bị mờ  " lưu là "Ảnh CCCD bị mờ". 9 ký tự, 1.001 ký tự, chỉ có khoảng trắng: M5 | [ ] Dev [ ] QC |
| R3 | Khách đọc được đúng nguyên văn lý do. Màn hình nhắc admin không ghi số giấy tờ, hệ thống không tự kiểm nội dung | Admin gõ 3 dòng: khách thấy 3 dòng | [ ] Dev [ ] QC |
| **Đơn nào từ chối được** | | | |
| R4 | Chỉ từ chối được đơn chờ duyệt. Đơn đã duyệt, bị từ chối, đã hủy: báo chung M4, đơn không đổi | Từ chối 1 đơn 2 lần: lần 2 báo M4, lý do lần 1 giữ nguyên | [ ] Dev [ ] QC |
| R5 | Tài khoản gửi đơn đang bị khóa, hoặc đơn trùng mã số thuế, số giấy phép với chủ sân khác: vẫn từ chối được | US-IDENTITY-008 báo M5 hoặc M6 với đơn này, US này từ chối được | [ ] Dev [ ] QC |
| R6 | Kiểm theo thứ tự: đăng nhập và quyền; lý do; đơn có tồn tại; đơn chờ duyệt. Báo lỗi đầu tiên gặp | Lý do trống với đơn đã hủy: M5, không phải M4 | [ ] Dev [ ] QC |
| **Kết quả từ chối** | | | |
| R7 | Từ chối thành công thì đơn thành bị từ chối, cùng lúc lưu lý do, người xử lý, thời điểm có kết quả. Thông tin và ảnh của đơn giữ nguyên | Từ chối lúc 14:00: đơn có đủ lý do, Dung, 14:00 | [ ] Dev [ ] QC |
| R8 | Từ chối không tạo hồ sơ chủ sân, không đổi vai trò, không khóa tài khoản | An có 1 vai trò khách hàng: sau khi bị từ chối vẫn 1 vai trò | [ ] Dev [ ] QC |
| R9 | Khách thấy lý do và thời điểm có kết quả khi xem đơn (US-IDENTITY-005), không thấy tên admin. Khách gửi đơn mới được ngay, không giới hạn số lần (US-IDENTITY-004) | Từ chối 14:00, gửi đơn mới 14:01: được | [ ] Dev [ ] QC |
| **Email** | | | |
| R10 | Từ chối thành công thì gửi 1 email tiếng Việt tới email tài khoản gửi đơn, kể cả khi tài khoản bị khóa. Email ghi tên kinh doanh, thời điểm từ chối theo giờ Việt Nam, lý do, và câu "Bạn có thể sửa thông tin và gửi đơn mới trên RallyHub.". Ngoài lý do admin gõ, email không có mã số thuế, số giấy phép, số điện thoại, ảnh hay link ảnh | An nhận 1 email có "Ảnh CCCD mặt trước bị mờ", 14:00 ngày 2 | [ ] Dev [ ] QC |
| R11 | Email gửi lỗi thì kết quả từ chối vẫn giữ, admin vẫn thấy từ chối thành công. Hệ thống không tự gửi lại | Lỗi 1 lần: 0 email, An vẫn thấy lý do ở US-IDENTITY-005 | [ ] Dev [ ] QC |
| **Không hoàn tác** | | | |
| R12 | Đơn bị từ chối không đưa về chờ duyệt, không chuyển sang đã duyệt, không sửa được lý do | Gõ sai lý do lúc 14:00: 14:01 không sửa được | [ ] Dev [ ] QC |
| **Cùng lúc** | | | |
| R13 | 1 đơn chỉ có 1 kết quả. Từ chối cùng lúc với khách hủy hoặc admin khác xử lý: bên nào xong trước thì tính bên đó, bên sau nhận M4 (D3 của US-IDENTITY-006) | 2 admin cùng từ chối: 1 thành công, 1 báo M4. Lưu 1 lý do, gửi 1 email | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền duyệt đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Đơn không tồn tại | Không tìm thấy đơn xin làm chủ sân. (cùng câu M3 của US-IDENTITY-005) | [ ] Dev [ ] QC |
| M4 | Đơn đã duyệt, bị từ chối hoặc đã hủy (R4, R13) | Đơn không còn ở trạng thái chờ duyệt. (cùng câu M4 của US-IDENTITY-006) | [ ] Dev [ ] QC |
| M5 | Lý do trống, dưới 10 hoặc trên 1.000 ký tự (R2) | Vui lòng nhập lý do từ chối, từ 10 đến 1.000 ký tự. | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Chi tiết đơn (admin) (US-IDENTITY-007) | Admin | Nút Từ chối, chỉ hiện khi đơn chờ duyệt. Bấm vào thì mở ô nhập lý do, có câu nhắc "Khách sẽ đọc được lý do này. Không ghi số giấy tờ." và câu hỏi lại "Từ chối đơn này? Không hoàn tác được." Xong hoặc gặp M4 thì tải lại đơn để hiện trạng thái mới | Chưa có |
| Email kết quả từ chối | Khách hàng | Theo R10. Tiêu đề "Đơn xin làm chủ sân chưa được duyệt" | Chưa có mẫu email. Chức năng gửi email đã có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Dung từ chối đơn chờ duyệt của An với "  Ảnh CCCD mặt trước bị mờ  ": thành công. Admin mở chi tiết: bị từ chối, lý do "Ảnh CCCD mặt trước bị mờ", người xử lý là Dung, có thời điểm có kết quả, thông tin và ảnh như lúc gửi | R2, R7 | [ ] Dev [ ] QC |
| AC-02 | Chưa đăng nhập mà từ chối đơn: M1. Khách hàng, chủ sân, nhân viên sân từ chối đơn: tất cả báo M2. Đơn vẫn chờ duyệt | R1 | [ ] Dev [ ] QC |
| AC-03 | Từ chối với lý do trống, "     ", 9 ký tự, 1.001 ký tự: cả 4 báo M5, đơn vẫn chờ duyệt. Lý do đúng 10 ký tự, và đúng 1.000 ký tự với 1 đơn khác: cả 2 thành công | R2 | [ ] Dev [ ] QC |
| AC-04 | Từ chối với lý do 3 dòng, có đoạn "<b>mờ</b>": khách mở chi tiết đơn và mở email đều thấy đúng 3 dòng và nguyên văn "<b>mờ</b>", không thành chữ đậm | R3 | [ ] Dev [ ] QC |
| AC-05 | Từ chối lần lượt đơn đã duyệt, đơn bị từ chối, đơn đã hủy: cả 3 báo M4. Trạng thái, lý do, người xử lý, thời điểm có kết quả của 3 đơn không đổi, không có email mới | R4, R12 | [ ] Dev [ ] QC |
| AC-06 | Từ chối đơn của tài khoản bị khóa: thành công, hộp thư của tài khoản đó có 1 email. Từ chối đơn trùng mã số thuế với chủ sân khác: thành công | R5, R10 | [ ] Dev [ ] QC |
| AC-07 | Lý do trống với đơn đã hủy: M5. Lý do trống với mã đơn không tồn tại: M5. Lý do đúng với mã đơn không tồn tại: M3 | R6 | [ ] Dev [ ] QC |
| AC-08 | Sau khi bị từ chối, An xem thông tin tài khoản: có đúng 1 vai trò khách hàng, không có hồ sơ chủ sân. An thêm 1 cơ sở yêu thích: thành công | R8 | [ ] Dev [ ] QC |
| AC-09 | An mở chi tiết đơn bị từ chối: thấy lý do và thời điểm có kết quả, không thấy tên admin. An tải 2 ảnh mới, gửi đơn 2: thành công. Đơn 1 vẫn là bị từ chối, giữ nguyên lý do | R9 | [ ] Dev [ ] QC |
| AC-10 | Từ chối đơn có đủ mọi trường: hộp thư của An có đúng 1 email tiếng Việt, có tên kinh doanh, thời điểm từ chối theo giờ Việt Nam, lý do, câu mời gửi đơn mới. Không có mã số thuế, số giấy phép, số điện thoại, ảnh, link ảnh | R10 | [ ] Dev [ ] QC |
| AC-11 | Tắt máy chủ email, từ chối đơn: admin thấy thành công, An thấy lý do ở chi tiết đơn. Bật lại máy chủ email: không có email nào tự gửi | R11 | [ ] Dev [ ] QC |
| AC-12 | 2 admin từ chối cùng 1 đơn một lúc với 2 lý do khác nhau: 1 thành công, 1 báo M4. Đơn lưu đúng lý do và tên của admin thành công, có 1 email. Chỉ kiểm bằng test tự động | R13 | [ ] Dev [ ] QC |
| AC-13 | Khách hủy đơn trước khi thao tác từ chối ghi xong: admin nhận M4, đơn là đã hủy, không có lý do từ chối, không có email. Chỉ kiểm bằng test tự động | R13 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm Từ chối 2 lần | 1 lần thành công, lần kia báo M4. 1 email | [ ] Dev [ ] QC |
| Mất mạng sau khi từ chối thành công, admin bấm lại | Báo M4, màn hình tải lại và hiện bị từ chối | [ ] Dev [ ] QC |
| 1 admin duyệt, 1 admin từ chối cùng lúc | Theo R13: đơn có 1 kết quả, bên sau nhận M4. Khách chỉ nhận email của kết quả đó | [ ] Dev [ ] QC |
| Từ chối nhầm | Không hoàn tác. Khách gửi đơn mới với ảnh mới, admin duyệt đơn mới | [ ] Dev [ ] QC |
| Admin gõ số giấy tờ vào lý do | Hệ thống không chặn, khách thấy trong ứng dụng và email. Màn hình đã nhắc trước (mục 7) | [ ] Dev [ ] QC |
| Đơn đã bị xóa khỏi hệ thống (chưa có chức năng xóa đơn) | Báo M3 | [ ] Dev [ ] QC |
| Admin bị khóa hoặc bị gỡ quyền khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Xem đơn: US-IDENTITY-007. Duyệt đơn: US-IDENTITY-008.
- Gửi đơn mới sau khi bị từ chối: US-IDENTITY-004.
- Sửa lý do, hoàn tác khi từ chối nhầm, từ chối đơn đã duyệt.
- Danh sách lý do có sẵn để chọn, từ chối nhiều đơn 1 lần.
- Cấm 1 người gửi đơn sau nhiều lần bị từ chối.
- Khóa tài khoản: chưa có chức năng. Khi kiểm AC-06 thì đổi sẵn trong dữ liệu test.
- Thông báo trong ứng dụng, email bằng tiếng Anh, tự gửi lại email lỗi.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Lý do từ chối nhập thế nào? | Bắt buộc, admin tự gõ, 10 đến 1.000 ký tự | 2026-12-25 |
| D2 | Email từ chối có ghi lý do không? | Có, kèm tên kinh doanh và câu mời gửi đơn mới. Màn hình nhắc admin không ghi số giấy tờ | 2026-12-25 |
| D3 | Tài khoản gửi đơn bị khóa có từ chối được không? | Được, vẫn gửi email | 2026-12-25 |
| D4 | Từ chối nhầm, gõ sai lý do có sửa được không? | Không. Màn hình hỏi lại 1 lần. Khách gửi đơn mới | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng từ chối đơn |

## Flow

```text
Admin               API RallyHub                               Database
  |                      |                                            |
  |--- mã đơn + lý do -->|                                            |
  |                      |                                            |
  |                      |-- 1. Đăng nhập, có quyền duyệt đơn?        |
  |<-- M1, M2 -----------|   không                                    |
  |                      |                                            |
  |                      |-- 2. Lý do 10 đến 1.000 ký tự?             |
  |<-- M5 ---------------|   không                                    |
  |                      |                                            |
  |                      |--- 3. tìm theo mã đơn, KHÓA đơn đó ------->|
  |                      |<-- trạng thái hiện tại, hoặc không có -----|
  |<-- M3 ---------------|   không có                                 |
  |<-- M4 ---------------|   không còn chờ duyệt                      |
  |                      |                                            |
  |                      |--- 4. lưu cùng lúc, MỞ KHÓA: ------------->|
  |                      |      a. đơn thành bị từ chối               |
  |                      |      b. lý do                              |
  |                      |      c. người từ chối, thời điểm           |
  |                      |                                            |
  |                      |-- 5. Sau khi lưu xong:                     |
  |                      |      gửi email có lý do, lỗi thì vẫn giữ   |
  |                      |      kết quả                               |
  |<-- bị từ chối -------|                                            |
  |                      |                                            |
```

Ba điểm khác với US-IDENTITY-008:

- Không kiểm tài khoản bị khóa và không kiểm trùng mã số thuế, số giấy phép (R5). Đó là điều kiện để duyệt. Nếu chặn cả ở đây thì đơn bị trùng không xử lý được, nằm chờ mãi.
- Lý do kiểm trước khi khóa đơn (R6), vì chỉ cần dữ liệu admin gửi lên.
- Không tạo hồ sơ chủ sân, không đổi vai trò (R8), nên không cần xóa cache quyền.

Giống US-IDENTITY-008: khóa đơn trước rồi mới kiểm trạng thái (R13), lưu xong mới gửi email (R11).
