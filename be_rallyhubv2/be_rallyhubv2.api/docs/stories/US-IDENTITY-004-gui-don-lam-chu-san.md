---
id: US-IDENTITY-004
title: Gửi đơn xin làm chủ sân
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-003]
touches_db: true
updated: 2026-12-25
---

# US-IDENTITY-004: Gửi đơn xin làm chủ sân

## 1. User story

- Là **khách hàng**, tôi gửi đơn xin làm chủ sân kèm giấy tờ, để được duyệt và đưa sân của mình lên RallyHub.
- Là **khách hàng có đơn bị từ chối hoặc đã tự hủy**, tôi gửi đơn mới, để được xét duyệt lại.
- Là **admin**, tôi muốn đơn gửi lên có đủ thông tin và số điện thoại, để xét duyệt và liên hệ được với người gửi.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Gửi đơn không có giấy phép | An nhập "Sân cầu lông An Phú", người đại diện "Nguyễn Văn An", 0912345678, 2 ảnh CCCD, tích ô đồng ý, gửi lúc 08:00 | 1 đơn chờ duyệt, thời điểm đồng ý là 08:00 |
| Gửi khi đang có đơn chờ | 08:05 An gửi thêm 1 đơn với 2 ảnh mới | Báo M13. Vẫn chỉ có 1 đơn |
| Nộp lại sau khi bị từ chối | Đơn 1 bị từ chối. An tải 2 ảnh CCCD mới, gửi lại | Đơn 2 chờ duyệt. Đơn 1 vẫn là bị từ chối |
| Mã số thuế đã có chủ sân dùng | Bình là chủ sân với mã số thuế 0101234567. An gửi đơn với cùng mã | Báo M15, không có đơn mới |
| Thiếu ảnh giấy phép | An nhập số giấy phép "41A8012345", không có ảnh giấy phép | Báo M8, không có đơn mới |

## 3. Thông tin của đơn

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Tên kinh doanh | Tên khách dùng để kinh doanh sân | Sân cầu lông An Phú | Có | [ ] Dev [ ] QC |
| Người đại diện | Họ tên người chịu trách nhiệm, như trên CCCD | Nguyễn Văn An | Có | [ ] Dev [ ] QC |
| Số điện thoại | Admin dùng để liên hệ về đơn này | 0912345678 | Có | [ ] Dev [ ] QC |
| Ảnh CCCD mặt trước, mặt sau | 2 mã ảnh nhận từ US-IDENTITY-003 | 2 mã ảnh | Có | [ ] Dev [ ] QC |
| Mã số thuế | Mã số thuế của người hoặc đơn vị kinh doanh | 0101234567 | Không | [ ] Dev [ ] QC |
| Số giấy phép kinh doanh | Số ghi trên giấy phép | 41A8012345 | Không, có thì phải kèm ảnh | [ ] Dev [ ] QC |
| Ảnh giấy phép kinh doanh | Mã ảnh nhận từ US-IDENTITY-003 | 1 mã ảnh | Không, có thì phải kèm số | [ ] Dev [ ] QC |
| Ghi chú | Lời nhắn cho admin | Sân mở cửa từ tháng 1 | Không | [ ] Dev [ ] QC |
| Đồng ý xử lý dữ liệu cá nhân | Khách tích ô đồng ý trên màn hình | Đã tích | Có | [ ] Dev [ ] QC |
| Thời điểm gửi, thời điểm đồng ý | Giờ hệ thống lúc nhận đơn | 08:00 ngày 25/12/2026 | Có (hệ thống tạo) | [ ] Dev [ ] QC |

## 4. Trạng thái

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chờ duyệt | Vừa gửi đơn thành công (R12) | Đã duyệt (US-IDENTITY-008), Bị từ chối (US-IDENTITY-009), Đã hủy (US-IDENTITY-006) |
| Đã duyệt | Admin duyệt | Không chuyển. Khách đã là chủ sân, không gửi đơn nữa |
| Bị từ chối | Admin từ chối | Không chuyển. Khách gửi đơn mới được (R14) |
| Đã hủy | Khách tự hủy | Không chuyển. Khách gửi đơn mới được (R14) |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được gửi** | | | |
| R1 | Phải đăng nhập và có quyền gửi đơn xin làm chủ sân. Vai trò khách hàng có quyền này. Tài khoản chỉ có vai trò admin không có (ADR-009) | Chưa đăng nhập: M1. Tài khoản admin: M2 | [ ] Dev [ ] QC |
| R2 | Mỗi người chỉ có tối đa 1 đơn chờ duyệt | An có 1 đơn chờ duyệt, gửi thêm: M13 | [ ] Dev [ ] QC |
| R3 | Người đã có đơn được duyệt (đã là chủ sân) không gửi đơn nữa | Bình là chủ sân, gửi đơn: M14 | [ ] Dev [ ] QC |
| **Thông tin trong đơn** | | | |
| R4 | Tên kinh doanh, người đại diện, ghi chú bỏ khoảng trắng hai đầu. Tên kinh doanh 1 đến 200 ký tự, người đại diện 1 đến 150 ký tự, ghi chú tối đa 1.000 ký tự | "  An Phú  " lưu là "An Phú". Tên kinh doanh "   ": M3. Ghi chú 1.001 ký tự: M10 | [ ] Dev [ ] QC |
| R5 | Số điện thoại bỏ khoảng trắng, dấu chấm, dấu gạch ngang; +84 ở đầu đổi thành 0. Sau đó phải đúng 10 chữ số và bắt đầu bằng 0 | "+84 912.345.678" lưu là 0912345678. "912345678", "02838123456": M5 | [ ] Dev [ ] QC |
| R6 | Mã số thuế không bắt buộc. Có nhập thì bỏ khoảng trắng và dấu gạch ngang, còn đúng 10, 12 hoặc 13 chữ số | "0101234567-001" lưu là 0101234567001. "01012345678" (11 số): M6 | [ ] Dev [ ] QC |
| R7 | Số giấy phép và ảnh giấy phép: có cả hai hoặc không có cái nào. Số giấy phép bỏ khoảng trắng hai đầu, đổi chữ hoa, tối đa 100 ký tự | " 41a8012345 " lưu là 41A8012345. Có số mà không có ảnh: M8. 101 ký tự: M7 | [ ] Dev [ ] QC |
| R8 | Phải tích ô đồng ý xử lý dữ liệu cá nhân. Đơn lưu thời điểm đồng ý theo giờ hệ thống lúc nhận đơn | Không tích: M11, không có đơn. Gửi lúc 08:00: lưu 08:00 | [ ] Dev [ ] QC |
| **Ảnh giấy tờ** | | | |
| R9 | Bắt buộc 1 ảnh CCCD mặt trước và 1 ảnh CCCD mặt sau | Chỉ có mặt trước: M9 | [ ] Dev [ ] QC |
| R10 | Mỗi ảnh phải do chính người gửi tải, đúng loại giấy tờ của ô đó, và chưa gắn với đơn nào. Sai 1 điều kiện: M12 | An dùng mã ảnh của Bình, hoặc mã ảnh mặt sau ở ô mặt trước: cả 2 báo M12 | [ ] Dev [ ] QC |
| **Trùng với chủ sân khác** | | | |
| R11 | Mã số thuế hoặc số giấy phép đã có trong đơn được duyệt của người khác: không gửi được. Chỉ trùng với đơn chờ duyệt, bị từ chối hoặc đã hủy của người khác: vẫn gửi được | Bình đã duyệt với 0101234567, An dùng mã này: M15. Bình mới chờ duyệt: An gửi được, admin quyết | [ ] Dev [ ] QC |
| **Kết quả gửi** | | | |
| R12 | Gửi thành công: có 1 đơn chờ duyệt và các ảnh trong đơn chuyển sang đã gắn với đơn. Gửi không thành công: không có đơn, ảnh vẫn chưa dùng | Báo M15 xong, An sửa mã số thuế, gửi lại với đúng 2 ảnh cũ: được | [ ] Dev [ ] QC |
| R13 | Gửi đơn xong không gửi email. Email chỉ gửi khi có kết quả duyệt (US-IDENTITY-008, US-IDENTITY-009) | Gửi 1 đơn: 0 email | [ ] Dev [ ] QC |
| **Nộp lại** | | | |
| R14 | Đơn gần nhất bị từ chối hoặc đã hủy thì gửi đơn mới được ngay. Đơn mới theo đúng các quy tắc trên, đơn cũ không đổi | Đơn 1 bị từ chối lúc 09:00, gửi đơn 2 lúc 09:01: được. An có 2 đơn | [ ] Dev [ ] QC |
| R15 | Nộp lại phải tải ảnh mới, vì ảnh cũ đã gắn với đơn cũ. Không giới hạn thêm số lần nộp, chỉ có giới hạn 20 ảnh trong 24 giờ của US-IDENTITY-003 | Mỗi đơn cần ít nhất 2 ảnh, nên 20 ảnh gửi được nhiều nhất 10 đơn | [ ] Dev [ ] QC |
| **Thứ tự kiểm** | | | |
| R16 | Kiểm theo thứ tự: đăng nhập và quyền; thông tin trong đơn (R4 đến R9), báo mọi lỗi cùng lúc; đã là chủ sân; đơn chờ duyệt; ảnh (R10); mã số thuế; số giấy phép | Đang có đơn chờ duyệt mà gửi đơn thiếu số điện thoại: M5, không phải M13 | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền gửi đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Tên kinh doanh trống hoặc dài quá 200 ký tự | Vui lòng nhập tên kinh doanh, tối đa 200 ký tự. | [ ] Dev [ ] QC |
| M4 | Người đại diện trống hoặc dài quá 150 ký tự | Vui lòng nhập họ tên người đại diện, tối đa 150 ký tự. | [ ] Dev [ ] QC |
| M5 | Số điện thoại trống hoặc sai R5 | Số điện thoại phải gồm 10 chữ số và bắt đầu bằng 0. | [ ] Dev [ ] QC |
| M6 | Mã số thuế sai R6 | Mã số thuế phải gồm 10, 12 hoặc 13 chữ số. | [ ] Dev [ ] QC |
| M7 | Số giấy phép dài quá 100 ký tự | Số giấy phép kinh doanh tối đa 100 ký tự. | [ ] Dev [ ] QC |
| M8 | Có số giấy phép mà thiếu ảnh, hoặc có ảnh mà thiếu số | Vui lòng cung cấp cả số và ảnh giấy phép kinh doanh. | [ ] Dev [ ] QC |
| M9 | Thiếu ảnh CCCD mặt trước hoặc mặt sau | Vui lòng tải đủ ảnh CCCD mặt trước và mặt sau. | [ ] Dev [ ] QC |
| M10 | Ghi chú dài quá 1.000 ký tự | Ghi chú tối đa 1.000 ký tự. | [ ] Dev [ ] QC |
| M11 | Không tích ô đồng ý | Vui lòng đồng ý cho RallyHub xử lý dữ liệu cá nhân. | [ ] Dev [ ] QC |
| M12 | Ảnh sai R10: không tồn tại, của người khác, sai loại, đã gắn với đơn | Ảnh giấy tờ không hợp lệ. Vui lòng tải lại ảnh. | [ ] Dev [ ] QC |
| M13 | Đang có đơn chờ duyệt (R2) | Bạn đang có đơn chờ duyệt. | [ ] Dev [ ] QC |
| M14 | Đã là chủ sân (R3) | Bạn đã là chủ sân. | [ ] Dev [ ] QC |
| M15 | Mã số thuế đã thuộc chủ sân khác (R11) | Mã số thuế này đã được chủ sân khác sử dụng. | [ ] Dev [ ] QC |
| M16 | Số giấy phép đã thuộc chủ sân khác (R11) | Số giấy phép kinh doanh này đã được chủ sân khác sử dụng. | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đăng ký làm chủ sân | Khách hàng | Ô đồng ý nằm trước 3 ô ảnh, kèm câu "Tôi đồng ý cho RallyHub xử lý thông tin và ảnh giấy tờ trong đơn này để xét duyệt làm chủ sân." Bên dưới là các ô thông tin ở mục 3 và nút Gửi đơn. Gửi xong hiện trạng thái Chờ duyệt | Chưa có |
| Đăng ký làm chủ sân, khi nộp lại | Khách hàng | Điền sẵn thông tin chữ của đơn gần nhất (lấy từ US-IDENTITY-005). Ô ảnh và ô đồng ý để trống | Chưa có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | An gửi đơn chỉ có thông tin bắt buộc và 2 ảnh CCCD: thành công, đơn ở trạng thái chờ duyệt, hộp thư của An không có email mới | R9, R12, R13 | [ ] Dev [ ] QC |
| AC-02 | An gửi đơn có đủ mọi trường, gồm mã số thuế, số và ảnh giấy phép, ghi chú: thành công, thông tin lưu đúng như đã nhập | R6, R7, R12 | [ ] Dev [ ] QC |
| AC-03 | Chưa đăng nhập mà gửi đơn: M1. Tài khoản chỉ có vai trò admin gửi đơn: M2 | R1 | [ ] Dev [ ] QC |
| AC-04 | An đang có đơn chờ duyệt, tải 2 ảnh mới rồi gửi đơn đúng: M13. Bình là chủ sân, gửi đơn đúng: M14. Cả 2 không có đơn mới | R2, R3 | [ ] Dev [ ] QC |
| AC-05 | Gửi đơn với tên kinh doanh "   ", rồi 201 ký tự: cả 2 báo M3. Người đại diện trống, rồi 151 ký tự: cả 2 báo M4. Ghi chú 1.001 ký tự: M10 | R4 | [ ] Dev [ ] QC |
| AC-06 | Gửi đơn với "  An Phú  " và "+84 912.345.678": thành công, đơn lưu "An Phú" và 0912345678 | R4, R5 | [ ] Dev [ ] QC |
| AC-07 | Gửi đơn với số điện thoại trống, "912345678", "02838123456", "09123abc78": cả 4 báo M5 | R5 | [ ] Dev [ ] QC |
| AC-08 | Gửi đơn với mã số thuế "01012345678" (11 số), "01012abc67": cả 2 báo M6. 3 người khác nhau gửi với mã 10 số, 12 số, "0101234567-001": cả 3 thành công | R6 | [ ] Dev [ ] QC |
| AC-09 | Gửi đơn có số giấy phép mà không có ảnh, rồi có ảnh mà không có số: cả 2 báo M8. Số giấy phép 101 ký tự kèm ảnh: M7 | R7 | [ ] Dev [ ] QC |
| AC-10 | Gửi đơn không tích ô đồng ý: M11, không có đơn. Tích rồi gửi lúc 08:00: thành công, thời điểm đồng ý là 08:00. Kiểm giờ bằng test tự động | R8 | [ ] Dev [ ] QC |
| AC-11 | Gửi đơn chỉ có ảnh mặt trước, rồi chỉ có ảnh mặt sau: cả 2 báo M9 | R9 | [ ] Dev [ ] QC |
| AC-12 | An gửi đơn lần lượt với: mã ảnh không tồn tại, mã ảnh của Bình, mã ảnh mặt sau ở ô mặt trước, mã ảnh đã dùng trong đơn cũ. Cả 4 báo M12, không có đơn mới | R10 | [ ] Dev [ ] QC |
| AC-13 | Bình đã được duyệt với mã số thuế 0101234567 và giấy phép 41A8012345. An gửi đơn với mã "0101234567": M15. Gửi với giấy phép "41a8012345" kèm ảnh: M16 | R7, R11 | [ ] Dev [ ] QC |
| AC-14 | Bình có đơn chờ duyệt với mã số thuế 0101234567. An gửi đơn cùng mã: thành công, có 2 đơn chờ duyệt | R11 | [ ] Dev [ ] QC |
| AC-15 | An gửi đơn báo M15, xóa mã số thuế rồi gửi lại với đúng 2 ảnh đó: thành công | R12 | [ ] Dev [ ] QC |
| AC-16 | Đơn 1 của An bị từ chối. An gửi đơn 2 với ảnh của đơn 1: M12. Tải 2 ảnh mới, gửi lại: thành công. Đơn 1 vẫn là bị từ chối, giữ nguyên thông tin và ảnh. Làm lại với đơn đã hủy: kết quả như vậy | R14, R15 | [ ] Dev [ ] QC |
| AC-17 | An đang có đơn chờ duyệt, gửi đơn thiếu số điện thoại và chưa tích ô đồng ý: báo M5 và M11 cùng lúc, không báo M13 | R16 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm Gửi đơn 2 lần, lần 2 tới sau khi lần 1 xong | Lần 2 báo M13. Chỉ có 1 đơn | [ ] Dev [ ] QC |
| Cùng tài khoản, 2 thiết bị gửi đơn cùng một lúc | 1 lần thành công, lần kia báo M13. Chỉ có 1 đơn | [ ] Dev [ ] QC |
| Mất mạng sau khi gửi thành công, khách gửi lại | Báo M13. Khách xem đơn đã gửi ở US-IDENTITY-005 | [ ] Dev [ ] QC |
| 2 người gửi cùng mã số thuế một lúc, chưa ai được duyệt | Cả 2 thành công (R11). Admin duyệt 1 đơn thì đơn kia không duyệt được, xử lý ở US-IDENTITY-008 | [ ] Dev [ ] QC |
| Admin duyệt đơn của Bình đúng lúc An gửi đơn cùng mã số thuế | An gửi thành công hoặc báo M15, tùy bên nào xong trước. Nếu thành công, đơn của An không duyệt được (US-IDENTITY-008) | [ ] Dev [ ] QC |
| Ảnh tải từ nhiều ngày trước, chưa dùng | Vẫn dùng được, ảnh chưa dùng không có hạn | [ ] Dev [ ] QC |
| Ảnh đã bị xóa khỏi hệ thống (chưa có chức năng xóa ảnh) | Báo M12 | [ ] Dev [ ] QC |
| Tài khoản bị khóa khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau khi khóa. Đơn đã gửi vẫn giữ | [ ] Dev [ ] QC |
| Muốn sửa đơn đang chờ duyệt | Hủy đơn (US-IDENTITY-006), rồi gửi đơn mới với ảnh mới | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Tải ảnh giấy tờ: US-IDENTITY-003.
- Xem đơn, xem lại ảnh: US-IDENTITY-005. Hủy đơn: US-IDENTITY-006.
- Admin xem, duyệt, từ chối đơn: US-IDENTITY-007, US-IDENTITY-008, US-IDENTITY-009.
- Sửa đơn đang chờ duyệt.
- Báo cho admin khi có đơn mới. Admin tự vào danh sách đơn (US-IDENTITY-007).
- Xác minh số điện thoại bằng mã, tra mã số thuế hoặc giấy phép với cơ quan nhà nước.
- Rút lại sự đồng ý, xóa dữ liệu cá nhân theo yêu cầu.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Mã số thuế có bắt buộc không? | Không. Có nhập thì phải đúng 10, 12 hoặc 13 chữ số | 2026-12-25 |
| D2 | Đơn có cần số điện thoại không? Định dạng nào? | Có, bắt buộc. 10 chữ số, bắt đầu bằng 0, +84 đổi thành 0 | 2026-12-25 |
| D3 | Mã số thuế, số giấy phép trùng với người khác thì chặn lúc nào? | Trùng đơn đã duyệt: chặn ngay khi gửi, báo rõ. Trùng đơn đang chờ: vẫn cho gửi, admin quyết | 2026-12-25 |
| D4 | Có giới hạn số lần nộp lại không? | Không giới hạn thêm. Giới hạn 20 ảnh trong 24 giờ là đủ | 2026-12-25 |
| D5 | Gửi đơn xong có gửi email không? | Không. Chỉ gửi email khi có kết quả duyệt | 2026-12-25 |
| D6 | Có cần khách đồng ý xử lý dữ liệu cá nhân không? | Có, bắt buộc tích ô đồng ý, lưu thời điểm đồng ý theo giờ hệ thống lúc nhận đơn | 2026-12-25 |
| D7 | Giấy tờ nào bắt buộc? | CCCD 2 mặt. Giấy phép kinh doanh không bắt buộc, có thì phải đủ số và ảnh | 2026-12-25 |
| D8 | Nộp lại là sửa đơn cũ hay tạo đơn mới? | Tạo đơn mới với ảnh mới, đơn cũ giữ nguyên | 2026-12-25 |
| D9 | Có được sửa đơn đang chờ duyệt không? | Không. Hủy rồi gửi đơn mới | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng gửi đơn |

## Flow

```text
Khách               API RallyHub                             Database
  |                      |                                          |
  |--- đơn + mã ảnh ---->|                                          |
  |                      |                                          |
  |                      |-- 1. Đăng nhập, có quyền gửi đơn?        |
  |<-- M1, M2 -----------|   không                                  |
  |                      |                                          |
  |                      |-- 2. Thông tin đủ và đúng, đã đồng ý?    |
  |<-- M3 đến M11 -------|   không: báo mọi lỗi cùng lúc            |
  |                      |                                          |
  |                      |-- 3. Chưa là chủ sân?                    |
  |<-- M14 --------------|   đã là chủ sân                          |
  |                      |                                          |
  |                      |-- 4. Không có đơn chờ duyệt?             |
  |<-- M13 --------------|   đang có đơn chờ                        |
  |                      |                                          |
  |                      |-- 5. Ảnh của chính khách, đúng loại,     |
  |                      |      chưa dùng?                          |
  |<-- M12 --------------|   không                                  |
  |                      |                                          |
  |                      |-- 6. Mã số thuế, số giấy phép chưa thuộc |
  |                      |      chủ sân khác?                       |
  |<-- M15, M16 ---------|   đã thuộc người khác                    |
  |                      |                                          |
  |                      |--- 7. lưu cùng lúc: đơn chờ duyệt ------>|
  |                      |      + đánh dấu ảnh đã gắn với đơn       |
  |                      |<-- xong, hoặc unique index chặn ---------|
  |<-- M13 --------------|   bị chặn: hủy cả hai, ảnh vẫn chưa dùng |
  |                      |                                          |
  |<-- đơn chờ duyệt ----|   không gửi email                        |
  |                      |                                          |
```

Vì sao không cần khóa, và vì sao lưu cùng lúc:

- Bước 4 bắt trường hợp thường gặp: đang có đơn chờ mà gửi thêm. Khi 2 điện thoại gửi cùng lúc, cả 2 có thể qua bước 4, unique index ở bước 7 chặn đơn thứ hai và khách thấy M13.
- Unique index `ux_owner_requests_one_pending_per_user` đã có, nhưng chưa có trong `ConstraintErrorMap`. Khi code phải thêm để ra M13.
- Bước 7 tạo đơn và đánh dấu ảnh trong cùng một transaction: cùng thành công hoặc cùng hủy (R12). Không để đơn đã có mà ảnh vẫn là chưa dùng.
