---
id: US-IDENTITY-008
title: Admin duyệt đơn xin làm chủ sân
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-007]
touches_db: false
updated: 2026-12-25
---

# US-IDENTITY-008: Admin duyệt đơn xin làm chủ sân

## 1. User story

- Là **admin**, tôi duyệt đơn xin làm chủ sân đang chờ, để người gửi đưa được sân của họ lên RallyHub.
- Là **khách hàng có đơn được duyệt**, tôi nhận email và có ngay quyền chủ sân, để bắt đầu dùng mà không phải đăng nhập lại.
- Là **chủ sân**, tôi vẫn giữ vai trò khách hàng, để tiếp tục đặt sân ở nơi khác bằng cùng tài khoản.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Duyệt đơn | Admin Dung duyệt đơn của An lúc 14:00 | Đơn đã duyệt, người xử lý là Dung lúc 14:00. An có 1 hồ sơ chủ sân "Sân cầu lông An Phú", 2 vai trò khách hàng và chủ sân, 1 email |
| Khách đã hủy đơn | An hủy đơn lúc 13:59, Dung bấm duyệt lúc 14:00 | Báo M4. Đơn vẫn là đã hủy, An không thành chủ sân |
| Trùng mã số thuế | Bình là chủ sân với mã số thuế 0101234567. Dung duyệt đơn của An có cùng mã | Báo M6. Đơn của An vẫn chờ duyệt |
| Tài khoản bị khóa | Tài khoản của Chi bị khóa. Dung duyệt đơn của Chi | Báo M5. Đơn của Chi vẫn chờ duyệt |
| Email gửi lỗi | Máy chủ email đang lỗi, Dung duyệt đơn của An | Đơn đã duyệt, An là chủ sân, 0 email |

## 3. Thông tin khi duyệt đơn

Admin chỉ chọn đơn. Các thông tin còn lại do hệ thống tạo.

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Mã đơn | Đơn cần duyệt, lấy từ US-IDENTITY-007 | 1 mã đơn | Có | [ ] Dev [ ] QC |
| Người xử lý | Admin đang đăng nhập | Lê Thị Dung | Có (hệ thống tạo) | [ ] Dev [ ] QC |
| Thời điểm có kết quả | Giờ hệ thống lúc duyệt | 14:00 ngày 2 | Có (hệ thống tạo) | [ ] Dev [ ] QC |
| Hồ sơ chủ sân: tên kinh doanh | Lấy từ đơn | Sân cầu lông An Phú | Có (hệ thống tạo) | [ ] Dev [ ] QC |
| Hồ sơ chủ sân: mô tả, logo | Để trống, chủ sân tự điền ở US khác | Trống | Không | [ ] Dev [ ] QC |

## 4. Trạng thái

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chờ duyệt | Khách đã gửi đơn (US-IDENTITY-004) | Đã duyệt: admin duyệt (R7). Các đường chuyển khác thuộc US-IDENTITY-006, US-IDENTITY-009 |
| Đã duyệt | Admin duyệt đơn | Không chuyển (R13) |
| Đã hủy, bị từ chối | Khách đã hủy, hoặc admin đã từ chối | Không duyệt được (R3) |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được duyệt** | | | |
| R1 | Phải đăng nhập và có quyền duyệt đơn xin làm chủ sân. Vai trò admin có quyền này. Khách hàng, chủ sân, nhân viên sân không có | Chưa đăng nhập: M1. Khách tự duyệt đơn của mình: M2 | [ ] Dev [ ] QC |
| **Đơn nào duyệt được** | | | |
| R2 | Đơn không có giấy phép hoặc mã số thuế vẫn duyệt được, vì 2 thông tin này không bắt buộc (US-IDENTITY-004) | Đơn chỉ có 2 ảnh CCCD: duyệt được | [ ] Dev [ ] QC |
| R3 | Chỉ duyệt được đơn chờ duyệt. Đơn đã duyệt, bị từ chối, đã hủy: báo chung M4, đơn không đổi | Duyệt 1 đơn 2 lần: lần 2 báo M4 | [ ] Dev [ ] QC |
| R4 | Tài khoản gửi đơn đang bị khóa thì không duyệt được. Đơn vẫn chờ duyệt. Mở khóa rồi thì duyệt được | Chi bị khóa: M5. Mở khóa, duyệt lại: được | [ ] Dev [ ] QC |
| R5 | Mã số thuế hoặc số giấy phép đã có trong đơn được duyệt của người khác thì không duyệt được. Đơn vẫn chờ duyệt, hệ thống không tự từ chối | Trùng mã số thuế: M6. Trùng số giấy phép: M7 | [ ] Dev [ ] QC |
| R6 | Kiểm theo thứ tự: đăng nhập và quyền; đơn có tồn tại; đơn chờ duyệt; tài khoản bị khóa; mã số thuế; số giấy phép. Báo lỗi đầu tiên gặp | Tài khoản bị khóa và trùng mã số thuế: chỉ báo M5 | [ ] Dev [ ] QC |
| **Kết quả duyệt** | | | |
| R7 | Duyệt thành công thì 4 việc cùng xảy ra: đơn thành đã duyệt; lưu người xử lý và thời điểm; tạo hồ sơ chủ sân; thêm vai trò chủ sân. 1 việc lỗi thì cả 4 không xảy ra, báo M8 | Thêm vai trò bị lỗi: đơn vẫn chờ duyệt, 0 hồ sơ chủ sân | [ ] Dev [ ] QC |
| R8 | Mỗi người có đúng 1 hồ sơ chủ sân, tên kinh doanh lấy từ đơn được duyệt. Mô tả và logo để trống | Đơn ghi "Sân cầu lông An Phú": hồ sơ có đúng tên này | [ ] Dev [ ] QC |
| R9 | Chỉ thêm vai trò chủ sân, không gỡ vai trò nào đang có (ADR-009) | An có 1 vai trò khách hàng: sau khi duyệt có 2 vai trò | [ ] Dev [ ] QC |
| R10 | Khách dùng được quyền chủ sân ngay sau khi duyệt, không cần đăng nhập lại. Bộ nhớ đệm đang lỗi thì chậm nhất 1 phút | Duyệt lúc 14:00:00, An đang mở ứng dụng: thao tác lúc 14:00:01 đã có quyền | [ ] Dev [ ] QC |
| **Email** | | | |
| R11 | Duyệt thành công thì gửi 1 email tiếng Việt tới email tài khoản gửi đơn. Email ghi tên kinh doanh, thời điểm duyệt theo giờ Việt Nam, và câu "Bạn đã là chủ sân trên RallyHub.". Không ghi mã số thuế, số giấy phép, số điện thoại, không có ảnh hay link ảnh | An nhận 1 email có "Sân cầu lông An Phú", 14:00 ngày 2 | [ ] Dev [ ] QC |
| R12 | Email gửi lỗi thì kết quả duyệt vẫn giữ, admin vẫn thấy duyệt thành công. Hệ thống không tự gửi lại | Lỗi 1 lần: 0 email, An vẫn là chủ sân và thấy đơn đã duyệt ở US-IDENTITY-005 | [ ] Dev [ ] QC |
| **Không hoàn tác** | | | |
| R13 | Đơn đã duyệt không đưa về chờ duyệt, không chuyển sang bị từ chối được | Duyệt nhầm lúc 14:00: 14:01 không có cách hoàn tác trong US này | [ ] Dev [ ] QC |
| **Cùng lúc** | | | |
| R14 | 1 đơn chỉ có 1 kết quả. Duyệt cùng lúc với khách hủy hoặc admin khác xử lý: bên nào xong trước thì tính bên đó, bên sau nhận M4 (D3 của US-IDENTITY-006) | 2 admin cùng duyệt: 1 thành công, 1 báo M4. 1 hồ sơ chủ sân, 1 email | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền duyệt đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Đơn không tồn tại | Không tìm thấy đơn xin làm chủ sân. (cùng câu M3 của US-IDENTITY-005) | [ ] Dev [ ] QC |
| M4 | Đơn đã duyệt, bị từ chối hoặc đã hủy (R3, R14) | Đơn không còn ở trạng thái chờ duyệt. (cùng câu M4 của US-IDENTITY-006) | [ ] Dev [ ] QC |
| M5 | Tài khoản gửi đơn đang bị khóa (R4) | Tài khoản gửi đơn đang bị khóa nên không duyệt được. | [ ] Dev [ ] QC |
| M6 | Mã số thuế đã thuộc chủ sân khác (R5) | Mã số thuế này đã được chủ sân khác sử dụng. (cùng câu M15 của US-IDENTITY-004) | [ ] Dev [ ] QC |
| M7 | Số giấy phép đã thuộc chủ sân khác (R5) | Số giấy phép kinh doanh này đã được chủ sân khác sử dụng. (cùng câu M16 của US-IDENTITY-004) | [ ] Dev [ ] QC |
| M8 | Hệ thống lỗi giữa chừng (R7) | Đã có lỗi xảy ra. Vui lòng thử lại sau. (câu đã có) | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Chi tiết đơn (admin) (US-IDENTITY-007) | Admin | Nút Duyệt, chỉ hiện khi đơn chờ duyệt. Bấm vào thì hỏi lại "Duyệt đơn này? Không hoàn tác được." Duyệt xong hoặc gặp M4 thì tải lại đơn để hiện trạng thái mới | Chưa có |
| Email kết quả duyệt | Khách hàng | Theo R11. Tiêu đề "Đơn xin làm chủ sân đã được duyệt" | Chưa có mẫu email. Chức năng gửi email đã có |

## 8. Tiêu chí nghiệm thu

Chưa có chức năng nào của chủ sân, nên việc dùng được quyền chủ sân (AC-08) kiểm bằng test tự động.

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Dung duyệt đơn chờ duyệt của An: thành công. Mở chi tiết đơn: đã duyệt, người xử lý là Dung, có thời điểm có kết quả, không có lý do từ chối. Có 1 hồ sơ chủ sân của An, đúng tên kinh doanh, mô tả và logo trống | R7, R8 | [ ] Dev [ ] QC |
| AC-02 | Chưa đăng nhập mà duyệt đơn: M1. Khách hàng, chủ sân, nhân viên sân duyệt đơn: tất cả báo M2. Đơn vẫn chờ duyệt | R1 | [ ] Dev [ ] QC |
| AC-03 | Duyệt đơn chỉ có thông tin bắt buộc, không có mã số thuế và giấy phép: thành công. Duyệt tiếp 1 đơn như vậy của người khác: thành công, không báo trùng | R2, R5 | [ ] Dev [ ] QC |
| AC-04 | Duyệt lần lượt đơn đã duyệt, đơn bị từ chối, đơn đã hủy: cả 3 báo M4. Trạng thái, người xử lý, thời điểm có kết quả, lý do từ chối của 3 đơn không đổi, không có email mới | R3, R13 | [ ] Dev [ ] QC |
| AC-05 | Duyệt đơn của tài khoản bị khóa: M5, đơn vẫn chờ duyệt. Mở khóa tài khoản, duyệt lại: thành công | R4 | [ ] Dev [ ] QC |
| AC-06 | Bình đã được duyệt với mã số thuế 0101234567 và giấy phép 41A8012345. Duyệt đơn của An cùng mã số thuế: M6. Duyệt đơn của Chi cùng giấy phép: M7. Cả 2 đơn vẫn chờ duyệt, An và Chi không có hồ sơ chủ sân, không có email | R5 | [ ] Dev [ ] QC |
| AC-07 | Đơn của tài khoản bị khóa, trùng cả mã số thuế và giấy phép: M5. Mở khóa, duyệt lại: M6. Đơn đã hủy của tài khoản bị khóa: M4. Mã đơn không tồn tại: M3 | R6 | [ ] Dev [ ] QC |
| AC-08 | An đang đăng nhập, vừa bị từ chối 1 thao tác cần quyền chủ sân. Dung duyệt đơn. An làm lại thao tác đó ngay, không đăng nhập lại: được. Chỉ kiểm bằng test tự động | R10 | [ ] Dev [ ] QC |
| AC-09 | Sau khi duyệt, An xem thông tin tài khoản: có đúng 2 vai trò khách hàng và chủ sân. An thêm 1 cơ sở yêu thích (chức năng của khách hàng): thành công | R9 | [ ] Dev [ ] QC |
| AC-10 | Duyệt đơn có đủ mọi trường: hộp thư của An có đúng 1 email tiếng Việt, có tên kinh doanh, thời điểm duyệt theo giờ Việt Nam, câu "Bạn đã là chủ sân trên RallyHub.". Không có mã số thuế, số giấy phép, số điện thoại, ảnh, link ảnh | R11 | [ ] Dev [ ] QC |
| AC-11 | Tắt máy chủ email, duyệt đơn: admin thấy thành công, đơn đã duyệt, An có vai trò chủ sân. Bật lại máy chủ email: không có email nào tự gửi | R12 | [ ] Dev [ ] QC |
| AC-12 | Làm cho bước thêm vai trò bị lỗi, duyệt đơn: M8, đơn vẫn chờ duyệt, không có hồ sơ chủ sân, không có email. Chỉ kiểm bằng test tự động | R7 | [ ] Dev [ ] QC |
| AC-13 | 2 admin duyệt cùng 1 đơn một lúc: 1 thành công, 1 báo M4. Có 1 hồ sơ chủ sân, 1 email. Chỉ kiểm bằng test tự động | R14 | [ ] Dev [ ] QC |
| AC-14 | Khách hủy đơn trước khi thao tác duyệt ghi xong: admin nhận M4, đơn là đã hủy, khách không có vai trò chủ sân, không có email. Chỉ kiểm bằng test tự động | R14 | [ ] Dev [ ] QC |
| AC-15 | An đã được duyệt, gửi đơn mới: báo "Bạn đã là chủ sân." (M14 của US-IDENTITY-004). An xem đơn của mình (US-IDENTITY-005): đã duyệt, không thấy tên admin | R7 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm Duyệt 2 lần | 1 lần thành công, lần kia báo M4. 1 hồ sơ chủ sân, 1 email | [ ] Dev [ ] QC |
| Mất mạng sau khi duyệt thành công, admin bấm lại | Báo M4, màn hình tải lại và hiện đã duyệt | [ ] Dev [ ] QC |
| 1 admin duyệt, 1 admin từ chối cùng lúc | Theo R14: đơn có 1 kết quả, bên sau nhận M4. Khách chỉ nhận email của kết quả đó | [ ] Dev [ ] QC |
| 2 admin cùng lúc duyệt 2 đơn khác nhau có cùng mã số thuế | 1 đơn được duyệt, đơn kia báo M6 và vẫn chờ duyệt. Trùng số giấy phép: báo M7 | [ ] Dev [ ] QC |
| Đơn đã trùng mã, không duyệt được | Admin từ chối đơn kèm lý do (US-IDENTITY-009) | [ ] Dev [ ] QC |
| Tài khoản bị khóa ngay sau khi duyệt | Khách vẫn có vai trò chủ sân nhưng không dùng được gì cho tới khi mở khóa | [ ] Dev [ ] QC |
| Tên kinh doanh có ký tự đặc biệt, vd "Sân <b>An Phú</b>" | Email hiện đúng nguyên văn như khách nhập, không thành chữ đậm hay link | [ ] Dev [ ] QC |
| Đơn đã bị xóa khỏi hệ thống (chưa có chức năng xóa đơn) | Báo M3 | [ ] Dev [ ] QC |
| Admin bị khóa hoặc bị gỡ quyền khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Xem đơn: US-IDENTITY-007. Từ chối đơn, gồm đơn bị trùng: US-IDENTITY-009.
- Thu hồi vai trò chủ sân, hoàn tác khi duyệt nhầm: US khác, chưa viết.
- Khóa và mở khóa tài khoản: chưa có chức năng. Khi kiểm AC-05, AC-07 thì đổi sẵn trong dữ liệu test.
- Chủ sân sửa hồ sơ, tạo cơ sở, thêm tài khoản nhận tiền.
- Ghi chú của admin khi duyệt, duyệt nhiều đơn 1 lần.
- Thông báo trong ứng dụng, email bằng tiếng Anh, tự gửi lại email lỗi.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Tài khoản gửi đơn bị khóa có duyệt được không? | Không, báo M5. Đơn vẫn chờ duyệt | 2026-12-25 |
| D2 | Mã số thuế, số giấy phép đã thuộc chủ sân khác? | Không duyệt được, báo trùng ở đâu. Đơn vẫn chờ, admin tự từ chối | 2026-12-25 |
| D3 | Email ghi gì, gửi lỗi thì sao? | Ghi tên kinh doanh và báo đã là chủ sân, không ghi số giấy tờ. Lỗi thì kết quả duyệt vẫn giữ, không tự gửi lại | 2026-12-25 |
| D4 | Bao lâu sau khi duyệt thì dùng được quyền chủ sân? | Ngay, không cần đăng nhập lại. Bộ nhớ đệm lỗi thì chậm nhất 1 phút | 2026-12-25 |
| D5 | Duyệt nhầm có hoàn tác được không? | Không. Màn hình hỏi lại 1 lần. Thu hồi vai trò chủ sân để US khác | 2026-12-25 |
| D6 | Duyệt có gỡ vai trò khách hàng không? | Không, chỉ thêm vai trò chủ sân (ADR-009) | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng duyệt đơn |

## Flow

```text
Admin               API RallyHub                               Database
  |                      |                                            |
  |--- mã đơn, Duyệt --->|                                            |
  |                      |                                            |
  |                      |-- 1. Đăng nhập, có quyền duyệt đơn?        |
  |<-- M1, M2 -----------|   không                                    |
  |                      |                                            |
  |                      |--- 2. tìm theo mã đơn, KHÓA đơn đó ------->|
  |                      |<-- trạng thái hiện tại, hoặc không có -----|
  |<-- M3 ---------------|   không có                                 |
  |<-- M4 ---------------|   không còn chờ duyệt                      |
  |                      |                                            |
  |                      |-- 3. Tài khoản gửi đơn không bị khóa?      |
  |<-- M5 ---------------|   đang bị khóa                             |
  |                      |                                            |
  |                      |-- 4. Mã số thuế, số giấy phép chưa thuộc   |
  |                      |      chủ sân khác?                         |
  |<-- M6, M7 -----------|   đã thuộc người khác                      |
  |                      |                                            |
  |                      |--- 5. lưu cùng lúc, MỞ KHÓA: ------------->|
  |                      |      a. đơn thành đã duyệt                 |
  |                      |      b. người duyệt, thời điểm             |
  |                      |      c. tạo hồ sơ chủ sân                  |
  |                      |      d. thêm vai trò chủ sân               |
  |                      |<-- xong, hoặc lỗi -------------------------|
  |<-- M6, M7, M8 -------|   lỗi: hủy cả 4, đơn vẫn chờ duyệt         |
  |                      |                                            |
  |                      |-- 6. Sau khi lưu xong:                     |
  |                      |      xóa cache quyền của khách             |
  |                      |      gửi email, lỗi thì vẫn giữ kết quả    |
  |<-- đã duyệt ---------|                                            |
  |                      |                                            |
```

Bốn điểm cần nhớ:

- Bước 2 khóa đơn trước rồi mới kiểm trạng thái, giống US-IDENTITY-006. Khách hủy hoặc admin khác xử lý cùng lúc thì bên sau nhận M4 (R14).
- Bước 5 làm 4 việc trong cùng một transaction (R7). Vai trò chủ sân quyết định khách dùng được chức năng gì. Tên kinh doanh nằm ở hồ sơ chủ sân, lúc này chưa có cơ sở nào.
- 2 admin cùng lúc duyệt 2 đơn khác nhau có cùng mã số thuế hoặc số giấy phép: khóa đơn không chặn được, unique index chặn. `ux_owner_requests_tax_code_approved` và `ux_owner_requests_business_license_approved` đã có, nhưng chưa có trong `ConstraintErrorMap`. Khi code phải thêm để ra M6, M7.
- Bước 6 chỉ chạy sau khi lưu xong (`IPostCommitActionQueue`), để không gửi email báo đã duyệt khi lưu bị lỗi. Email lỗi thì không tự gửi lại (R12). Xóa cache quyền để khách dùng được ngay (R10).
