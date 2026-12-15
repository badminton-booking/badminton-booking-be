---
id: US-IDENTITY-001
title: Đăng ký tài khoản bằng email và mật khẩu
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: []
touches_db: false
updated: 2026-12-16
---

# US-IDENTITY-001: Đăng ký tài khoản bằng email và mật khẩu

## 1. User story

- Là **khách chưa có tài khoản**, tôi đăng ký bằng email, mật khẩu và họ tên, để đặt sân và dùng các chức năng khác của khách.
- Là **khách vừa đăng ký**, tôi nhập mã xác thực nhận qua email, để kích hoạt tài khoản và được đăng nhập ngay.
- Là **khách chưa xác thực**, tôi xin gửi lại mã, để xác thực khi mã cũ hết hạn hoặc không nhận được.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Đăng ký mới | an@gmail.com chưa có tài khoản; mật khẩu "caulong123"; họ tên "Nguyễn Văn An"; lúc 08:00 | Tài khoản chưa xác thực, vai trò khách hàng. Email chứa mã 6 chữ số (vd 482913), dùng được tới 08:15 |
| Xác thực | 08:10 nhập an@gmail.com, "caulong123", 482913 | Tài khoản đã xác thực, An vào thẳng ứng dụng |
| Mã hết hạn | 08:16 mới nhập 482913 | Báo M9. Bấm Gửi lại, nhận mã mới |
| Đăng ký lại email chưa xác thực | An chưa xác thực, 08:05 đăng ký lại an@gmail.com với "caulong456" | Báo M6, không đổi gì, không gửi email. An vẫn dùng "caulong123" + 482913 |
| Sai 5 lần | Nhập sai mã 5 lần | Cả 5 lần báo M8, mã bị hủy. Lần 6 nhập đúng mã: báo M9 |
| Email Google | binh@gmail.com đang đăng nhập bằng Google, đăng ký bằng email này | Báo M6, tài khoản của Bình không đổi |
| Hết lượt gửi | Đăng ký 08:00 ngày 1 (lần gửi 1), gửi lại 9 lần tới 10:00; gửi lại lúc 15:00 | Báo M7. Từ 08:00 ngày 2 gửi được, đếm lại từ 0 |

## 3. Thông tin khi đăng ký và xác thực

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Email | Dùng để đăng nhập và nhận mã. Có ở màn Đăng ký, Nhập mã, Gửi lại | an@gmail.com | Có | [ ] Dev [ ] QC |
| Mật khẩu | Dùng để đăng nhập. Có ở màn Đăng ký và Nhập mã | caulong123 | Có | [ ] Dev [ ] QC |
| Họ tên | Tên hiển thị của khách. Chỉ ở màn Đăng ký | Nguyễn Văn An | Có | [ ] Dev [ ] QC |
| Mã xác thực | 6 chữ số gửi qua email. Chỉ ở màn Nhập mã | 482913 | Có | [ ] Dev [ ] QC |

## 4. Trạng thái

Tài khoản:

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chưa xác thực | Vừa đăng ký (R5) | Đã xác thực: nhập đúng mã (R13) hoặc đăng nhập Google cùng email (R19) |
| Đã xác thực | Xác thực xong | Bị khóa (chức năng khóa ngoài phạm vi) |
| Bị khóa | Admin khóa (chức năng chưa có) | Ngoài phạm vi US này |

Mã xác thực:

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Còn hiệu lực | Vừa gửi | Đã dùng, Hết hạn, Bị hủy, Bị thay |
| Đã dùng | Xác thực thành công | Không chuyển |
| Hết hạn | Quá 15 phút từ lúc gửi (R7) | Không chuyển. Gửi lại để có mã mới |
| Bị hủy | Sai lần thứ 5 (R14) | Không chuyển. Gửi lại để có mã mới |
| Bị thay | Có mã mới do gửi lại (R8) | Không chuyển |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Đăng ký** | | | |
| R1 | Bắt buộc email, mật khẩu, họ tên | Thiếu họ tên: báo M5, không tạo tài khoản, không gửi email | [ ] Dev [ ] QC |
| R2 | Email bỏ khoảng trắng hai đầu và đổi chữ thường trước khi lưu, so sánh. Phải đúng định dạng, tối đa 320 ký tự (như đăng nhập hiện có) | " An@Gmail.com " thành an@gmail.com. "an@" báo M2 | [ ] Dev [ ] QC |
| R3 | Mật khẩu dài 8 đến 128 ký tự, có ít nhất 1 chữ cái không dấu (a–z hoặc A–Z) và 1 chữ số. Chữ có dấu (á, đ, ư…) không tính là chữ cái | "caulong1" được. "cau1", "12345678", "abcdefgh", "đđđđđđđ1" báo M4 | [ ] Dev [ ] QC |
| R4 | Họ tên bỏ khoảng trắng hai đầu, còn 1 đến 150 ký tự | "  An  " lưu là "An". "   " hoặc 151 ký tự báo M5 | [ ] Dev [ ] QC |
| R5 | Tài khoản mới ở trạng thái chưa xác thực và chỉ có vai trò khách hàng (ADR-009) | Xác thực xong: 1 vai trò khách hàng, 0 vai trò khác | [ ] Dev [ ] QC |
| R6 | Email đã thuộc một tài khoản chưa xác thực, đã xác thực hoặc đăng nhập bằng Google: báo M6. Tài khoản bị khóa: báo M14. Cả hai trường hợp không đổi gì, không gửi email | An đăng ký 08:00, chưa xác thực, 08:05 đăng ký lại: M6, "caulong123" + mã lúc 08:00 vẫn dùng được | [ ] Dev [ ] QC |
| **Gửi mã** | | | |
| R7 | Mã gồm đúng 6 chữ số, dùng được trong 15 phút từ lúc gửi | Gửi 08:00: nhập lúc 08:14 được, lúc 08:16 báo M9 | [ ] Dev [ ] QC |
| R8 | Mỗi email chỉ có 1 mã còn hiệu lực. Gửi lại thì mã cũ hết hiệu lực và số lần sai về 0 | Mã A lúc 08:00, mã B lúc 08:02: nhập A báo M8 | [ ] Dev [ ] QC |
| R9 | Hai lần gửi mã cho cùng email cách nhau ít nhất 60 giây. Lần gửi khi đăng ký là lần gửi đầu tiên | Đăng ký 08:00:00. Gửi lại 08:00:30 báo M7, 08:01:00 gửi được | [ ] Dev [ ] QC |
| R10 | Tối đa 10 lần gửi mã cho một email trong 24 giờ, tính từ lần gửi đầu tiên. Hết 24 giờ thì đếm lại từ 0 | Lần 1 lúc 08:00 ngày 1, lần 10 lúc 10:00. Lần 11 lúc 15:00 báo M7. 08:00 ngày 2 gửi được | [ ] Dev [ ] QC |
| R11 | Email chứa mã viết bằng tiếng Việt, ghi mã và hạn 15 phút | 1 mẫu email duy nhất | [ ] Dev [ ] QC |
| R12 | Máy chủ email lỗi: đăng ký hoặc gửi lại vẫn thành công, lần gửi lỗi vẫn tính lượt | Lỗi lúc 08:00: vẫn sang màn Nhập mã. 08:01 bấm Gửi lại, nhận mã | [ ] Dev [ ] QC |
| **Xác thực** | | | |
| R13 | Xác thực cần email, mật khẩu, mã. Mật khẩu phải khớp mật khẩu đã đặt khi đăng ký. Đúng cả 3: tài khoản thành đã xác thực và được đăng nhập ngay | an@gmail.com + "caulong123" + 482913: vào thẳng ứng dụng, không qua màn Đăng nhập | [ ] Dev [ ] QC |
| R14 | Sai mật khẩu, sai mã, hoặc email không có tài khoản: báo M8. Mỗi lần sai mật khẩu hoặc sai mã tính 1 lần sai cho mã hiện tại. Lần sai thứ 5 thì mã bị hủy | Sai mật khẩu 2 lần, sai mã 3 lần: mã bị hủy. Lần 6 đúng cả hai: báo M9 | [ ] Dev [ ] QC |
| R15 | Xét mật khẩu và mã trước, rồi mới xét hạn của mã. Sai mật khẩu hoặc sai mã: báo M8 theo R14, kể cả khi mã đã hết hạn hoặc bị hủy. Đúng cả hai mà mã đã quá 15 phút hoặc đã bị hủy: báo M9 | Mã hết hạn 08:15. 08:16 nhập đúng: M9. 08:16 nhập sai mã: M8 | [ ] Dev [ ] QC |
| R16 | Xác thực email của tài khoản đã xác thực: báo M10. Tài khoản bị khóa: báo M14. Cả hai không xét mật khẩu và mã | Bấm Xác thực lần 2 sau khi đã thành công: M10 | [ ] Dev [ ] QC |
| **Gửi lại mã** | | | |
| R17 | Gửi lại chỉ cần email. Email chưa có tài khoản: báo M11. Tài khoản đã xác thực: báo M10. Tài khoản bị khóa: báo M14. Còn lại: gửi mã mới theo R8, R9, R10 | Gửi lại cho binh@gmail.com (Google): M10. Cho chua-co@gmail.com: M11 | [ ] Dev [ ] QC |
| **Đăng nhập và Google (đã có, giữ nguyên)** | | | |
| R18 | Đăng nhập bằng mật khẩu khi chưa xác thực: đúng mật khẩu thì báo M12 và màn hình chuyển sang Nhập mã, không tự gửi mã. Sai mật khẩu thì báo "Email hoặc mật khẩu không đúng." | 08:05 An đăng nhập "caulong123": M12, mã gửi lúc 08:00 vẫn dùng được tới 08:15 | [ ] Dev [ ] QC |
| R19 | Đăng nhập Google bằng email của tài khoản chưa xác thực: tài khoản thành đã xác thực, mật khẩu đã đặt bị xóa, chỉ còn đăng nhập bằng Google | An đăng ký "caulong123", chưa xác thực, đăng nhập Google: vào được. Đăng nhập "caulong123": "Email hoặc mật khẩu không đúng." | [ ] Dev [ ] QC |
| **Nơi lưu mã lỗi** | | | |
| R20 | Nơi lưu mã không truy cập được: đăng ký, xác thực, gửi lại đều báo M15, trước mọi kiểm tra tài khoản. Không đổi gì, đăng ký không tạo tài khoản, không gửi email | Nơi lưu mã tắt, đăng ký email đã có tài khoản: M15, không phải M6 | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Thiếu email (đăng ký, xác thực, gửi lại) | Vui lòng nhập email. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Email sai định dạng hoặc dài quá 320 ký tự | Email không hợp lệ. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Thiếu mật khẩu (đăng ký, xác thực) | Vui lòng nhập mật khẩu. (câu đã có) | [ ] Dev [ ] QC |
| M4 | Mật khẩu đăng ký sai R3 | Mật khẩu phải dài 8 đến 128 ký tự, có ít nhất 1 chữ cái không dấu và 1 chữ số. | [ ] Dev [ ] QC |
| M5 | Họ tên trống hoặc dài quá 150 ký tự | Vui lòng nhập họ tên, tối đa 150 ký tự. | [ ] Dev [ ] QC |
| M6 | Đăng ký bằng email đã có tài khoản (R6) | Email này đã được đăng ký. (câu đã có) | [ ] Dev [ ] QC |
| M7 | Gửi lại mã chưa đủ 60 giây hoặc đã đủ 10 lần trong 24 giờ | Bạn đã yêu cầu mã quá nhiều lần. Vui lòng thử lại sau. | [ ] Dev [ ] QC |
| M8 | Xác thực sai email, mật khẩu hoặc mã | Email, mật khẩu hoặc mã xác thực không đúng. | [ ] Dev [ ] QC |
| M9 | Xác thực đúng mật khẩu và mã, nhưng mã đã hết hạn hoặc bị hủy (R15) | Mã xác thực đã hết hạn. Vui lòng gửi lại mã. | [ ] Dev [ ] QC |
| M10 | Xác thực hoặc gửi lại cho tài khoản đã xác thực | Email đã được xác thực. Vui lòng đăng nhập. | [ ] Dev [ ] QC |
| M11 | Gửi lại cho email chưa có tài khoản | Email chưa được đăng ký. | [ ] Dev [ ] QC |
| M12 | Đăng nhập đúng mật khẩu khi chưa xác thực | Email của bạn chưa được xác thực. (câu đã có) | [ ] Dev [ ] QC |
| M13 | Thiếu mã, hoặc mã không phải đúng 6 chữ số | Mã xác thực gồm 6 chữ số. | [ ] Dev [ ] QC |
| M14 | Đăng ký, xác thực hoặc gửi lại bằng email của tài khoản bị khóa | Tài khoản này đã bị khóa. Vui lòng đăng ký bằng tài khoản khác. | [ ] Dev [ ] QC |
| M15 | Đăng ký, xác thực hoặc gửi lại khi nơi lưu mã không truy cập được (R20) | Đã có lỗi xảy ra. Vui lòng thử lại sau. (câu đã có) | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đăng ký | Khách | Ô email, mật khẩu, họ tên. Thành công thì sang màn Nhập mã | Chưa có |
| Nhập mã | Khách | Ô mã 6 số; giữ email và mật khẩu vừa nhập ở màn trước; nút Xác thực; nút Gửi lại mã (đếm ngược 60 giây) | Chưa có |
| Đăng nhập | Khách | Gặp M12 thì chuyển sang màn Nhập mã | BE có. FE cần thêm bước chuyển màn |
| Email xác thực | Khách | Tiếng Việt, mã 6 chữ số, hạn 15 phút | Chưa có mẫu email. Chức năng gửi email đã có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Đăng ký an@gmail.com, "caulong123", "Nguyễn Văn An": màn hình sang Nhập mã. Hộp thư an@gmail.com nhận email tiếng Việt có mã 6 chữ số và ghi hạn 15 phút | R1, R5, R7, R11 | [ ] Dev [ ] QC |
| AC-02 | Đăng ký " An@Gmail.com ", xác thực, đăng xuất, đăng nhập bằng "an@gmail.com": vào được. Đăng ký lại bằng "an@gmail.com": báo M6 | R2, R6 | [ ] Dev [ ] QC |
| AC-03 | Đăng ký lần lượt: thiếu email; email "an@"; email 321 ký tự; thiếu mật khẩu; họ tên "   "; họ tên 151 ký tự. Báo lần lượt M1, M2, M2, M3, M5, M5. Không tài khoản nào được tạo, không email nào được gửi | R1, R2, R4 | [ ] Dev [ ] QC |
| AC-04 | Đăng ký với mật khẩu "cau1", "12345678", "abcdefgh", "đđđđđđđ1", và một mật khẩu 129 ký tự có chữ và số: cả 5 báo M4. Với "caulong1": đăng ký được | R3 | [ ] Dev [ ] QC |
| AC-05 | Đăng ký với họ tên "  Nguyễn Văn An  ", xác thực xong, xem thông tin tài khoản: họ tên là "Nguyễn Văn An" | R4 | [ ] Dev [ ] QC |
| AC-06 | Đăng ký xong, nhập đúng email, mật khẩu, mã trong 15 phút: vào thẳng ứng dụng; thông tin tài khoản có đúng 1 vai trò là khách hàng. Đăng xuất, đăng nhập bằng mật khẩu: vào được | R5, R13 | [ ] Dev [ ] QC |
| AC-07 | Đăng ký bằng email của 3 tài khoản: mật khẩu đã xác thực, Google, bị khóa. 2 tài khoản đầu báo M6, tài khoản bị khóa báo M14. Không email nào được gửi, 2 chủ tài khoản chưa bị khóa vẫn đăng nhập như trước | R6 | [ ] Dev [ ] QC |
| AC-08 | An đăng ký "caulong123", "Nguyễn Văn An" lúc 08:00, chưa xác thực. 08:02 đăng ký lại an@gmail.com với "caulong456", "An Nguyễn": báo M6, không có email mới. Xác thực "caulong123" + mã lúc 08:00: thành công, họ tên vẫn là "Nguyễn Văn An" | R6 | [ ] Dev [ ] QC |
| AC-09 | Bình đăng ký an@gmail.com với "binh1234", không xác thực. An đăng ký an@gmail.com: M6. An bấm Gửi lại, nhận mã, xác thực với "caulong123" + mã đúng: M8, tài khoản vẫn chưa xác thực | R6, R13, R14 | [ ] Dev [ ] QC |
| AC-10 | Nhập sai mã 5 lần: cả 5 lần báo M8. Lần 6 nhập đúng mã: M9. Bấm Gửi lại, nhập mã mới: thành công | R14, R15 | [ ] Dev [ ] QC |
| AC-11 | Sai mật khẩu 2 lần, rồi sai mã 3 lần, lần 6 đúng cả hai: báo M9 | R14 | [ ] Dev [ ] QC |
| AC-12 | Mã gửi lúc 08:00. Lúc 08:16 nhập sai mã: báo M8. Nhập đúng mật khẩu và mã: báo M9 | R7, R15 | [ ] Dev [ ] QC |
| AC-13 | Xác thực với mã trống, mã "12a456", mã "12345": cả 3 báo M13 | R7 | [ ] Dev [ ] QC |
| AC-14 | Bấm Gửi lại 30 giây sau khi đăng ký: M7. Bấm lại sau 60 giây: nhận mã mới. Nhập mã lúc đăng ký: M8. Nhập mã mới: thành công | R8, R9, R17 | [ ] Dev [ ] QC |
| AC-15 | Đăng ký lúc 08:00, gửi lại 9 lần (cách nhau ít nhất 60 giây) tới 10:00. Gửi lại lúc 10:05: M7, không có email mới. Lúc 08:00 hôm sau gửi lại: nhận mã, xác thực được | R10 | [ ] Dev [ ] QC |
| AC-16 | Tắt máy chủ email, đăng ký: màn hình vẫn sang Nhập mã. 30 giây sau bấm Gửi lại: M7 (lần gửi lỗi đã tính lượt). Bật lại máy chủ email, 60 giây sau đăng ký bấm Gửi lại: nhận mã, xác thực được | R9, R12 | [ ] Dev [ ] QC |
| AC-17 | Xác thực email đã xác thực: M10. Gửi lại cho email đã xác thực và cho email tài khoản Google: cả 2 báo M10. Xác thực và gửi lại cho email tài khoản bị khóa: cả 2 báo M14 | R16, R17 | [ ] Dev [ ] QC |
| AC-18 | Gửi lại cho email chưa có tài khoản: M11. Xác thực với email chưa có tài khoản: M8 | R14, R17 | [ ] Dev [ ] QC |
| AC-19 | Đăng ký xong, đăng nhập đúng mật khẩu: báo M12, không có email mới, mã đã nhận vẫn xác thực được. Đăng nhập sai mật khẩu: "Email hoặc mật khẩu không đúng." | R18 | [ ] Dev [ ] QC |
| AC-20 | Đăng ký "caulong123", chưa xác thực, đăng nhập Google bằng cùng email: vào được. Đăng nhập "caulong123": "Email hoặc mật khẩu không đúng." Xác thực bằng mã đã nhận: M10 | R19 | [ ] Dev [ ] QC |
| AC-21 | Tắt nơi lưu mã. Đăng ký email mới: M15, không có tài khoản, không có email. Đăng ký email đã có tài khoản: M15. Xác thực, gửi lại: cả 2 báo M15. Bật lại, đăng ký email mới: thành công | R20 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm Đăng ký 2 lần, lần 2 tới sau khi lần 1 xong | Lần 2 báo M6. 1 tài khoản, 1 email | [ ] Dev [ ] QC |
| 2 lần đăng ký cùng một email mới tới cùng lúc (1 người bấm 2 lần liền, hoặc 2 người) | 1 lần thành công, lần kia báo M6. 1 tài khoản, 1 email | [ ] Dev [ ] QC |
| Mất mạng sau khi đăng ký thành công, gửi lại form | Báo M6. Dùng mã đã nhận, hoặc bấm Gửi lại | [ ] Dev [ ] QC |
| Bấm Xác thực 2 lần, hoặc 2 thiết bị cùng xác thực | 1 lần được đăng nhập, lần kia báo M10 | [ ] Dev [ ] QC |
| Bấm Gửi lại 2 lần, hoặc 2 thiết bị cùng gửi lại | 1 lần gửi được mã, lần kia báo M7. Chỉ mã của lần thành công dùng được | [ ] Dev [ ] QC |
| Tải lại màn Nhập mã, mất mật khẩu vừa nhập | Vào màn Đăng nhập, đăng nhập báo M12 rồi sang lại màn Nhập mã (R18) | [ ] Dev [ ] QC |
| Quên mật khẩu vừa đặt khi chưa xác thực, hoặc người khác đã đăng ký trước bằng email của mình | Đăng ký báo M6. Gửi lại mã được nhưng không xác thực được nếu không đúng mật khẩu (R13). Xử lý riêng, ngoài US này | [ ] Dev [ ] QC |
| Nơi lưu mã bị mất dữ liệu (máy chủ khởi động lại) | Không còn mã để so. Xác thực đúng mật khẩu: báo M9, bấm Gửi lại. Sai mật khẩu: M8. Số lần gửi trong 24 giờ có thể đếm lại từ 0 | [ ] Dev [ ] QC |
| Nơi lưu mã không truy cập được (máy chủ đang tắt) | Theo R20: mọi thao tác báo M15, không đổi gì | [ ] Dev [ ] QC |
| Đăng ký xong, đăng nhập Google cùng email trước khi xác thực | Theo R19. Nhập mã sau đó: M10 | [ ] Dev [ ] QC |
| Tài khoản bị khóa | Đăng ký, xác thực, gửi lại: M14. Đăng nhập: "Tài khoản này đã bị khóa." như hiện có | [ ] Dev [ ] QC |
| Tài khoản đã bị xóa (chưa có chức năng xóa tài khoản) | Đăng ký: M6, vì email không dùng lại được kể cả của tài khoản đã xóa. Gửi lại: M11. Xác thực: M8 | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Đăng nhập Google, đăng nhập bằng mật khẩu (đã có). R18, R19 chỉ ghi lại hành vi đang có, không sửa.
- Quên mật khẩu (kể cả khi tài khoản chưa xác thực), đổi mật khẩu, sửa hồ sơ.
- Thêm mật khẩu cho tài khoản Google.
- Đăng ký làm chủ sân.
- Khóa tài khoản, xóa tài khoản.
- Dọn tài khoản chưa xác thực.
- Xem sân, cơ sở: thuộc US xem sân. Tài khoản chưa xác thực dùng app như khách chưa đăng nhập (D2).
- Email bằng tiếng Anh.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Đăng ký xong có vai trò gì? | Chỉ vai trò khách hàng (ADR-009) | 2026-12-15 |
| D2 | Chưa xác thực có đăng nhập được không? | Không | 2026-12-15 |
| D3 | Xác thực bằng đường link hay mã? Hết hạn sau bao lâu? | Mã 6 chữ số, hạn 15 phút, sai 5 lần thì mã bị hủy | 2026-12-15 |
| D4 | Gửi lại mã: tối đa mấy lần, cách nhau bao lâu? | Cách nhau ít nhất 60 giây, tối đa 10 lần trong 24 giờ cho một email, tính cả lần gửi khi đăng ký | 2026-12-15 |
| D5 | 24 giờ đếm thế nào? | Tính từ lần gửi đầu tiên, hết 24 giờ đếm lại từ 0 | 2026-12-15 |
| D6 | Đăng ký bằng email đã đăng ký nhưng chưa xác thực? | Báo M6 như mọi email đã có tài khoản. Không đổi mật khẩu, họ tên, không gửi mã. Không có luồng "đăng ký lại" | 2026-12-15 |
| D7 | Quên mật khẩu vừa đặt, hoặc người khác đăng ký trước bằng email của mình? | Xử lý riêng (quên mật khẩu), ngoài US này | 2026-12-15 |
| D8 | Email đã dùng cho tài khoản Google? | Coi như email đã có tài khoản (M6). Thêm mật khẩu cho tài khoản Google để US khác | 2026-12-15 |
| D9 | Email đã có tài khoản: báo rõ hay báo chung? | Báo rõ "Email này đã được đăng ký.". Chấp nhận người lạ dò được email nào có tài khoản | 2026-12-15 |
| D10 | Quy tắc mật khẩu? | 8 đến 128 ký tự, ít nhất 1 chữ cái không dấu (a–z, A–Z) và 1 chữ số. Chữ có dấu không tính là chữ cái | 2026-12-15 |
| D11 | Thông tin bắt buộc khi đăng ký? | Email, mật khẩu, họ tên (1 đến 150 ký tự) | 2026-12-15 |
| D12 | Màn xác thực nhập gì? Xác thực xong có tự đăng nhập? | Nhập email, mật khẩu, mã. Mật khẩu phải khớp mật khẩu đã đặt khi đăng ký, để người đăng ký trước bằng email của người khác không được chủ email xác thực hộ khi chủ email bấm Gửi lại. Xong thì tự đăng nhập | 2026-12-15 |
| D13 | Sai mật khẩu khi xác thực? | Báo chung câu với sai mã (M8), cùng tính vào 5 lần sai | 2026-12-15 |
| D14 | Gửi lại thì mã cũ còn dùng được không? | Chỉ mã mới nhất dùng được, số lần sai về 0 | 2026-12-15 |
| D15 | Mã hết hạn hoặc bị hủy thì báo gì? | Báo riêng M9, gợi ý gửi lại | 2026-12-15 |
| D16 | Gửi lại mã cần nhập gì? | Chỉ email. Báo rõ email chưa đăng ký (M11) hoặc đã xác thực (M10) | 2026-12-15 |
| D17 | Xác thực email đã xác thực (bấm 2 lần)? | Báo M10 | 2026-12-15 |
| D18 | Đăng nhập khi chưa xác thực có tự gửi mã? | Không. Người dùng bấm Gửi lại mã | 2026-12-15 |
| D19 | Email viết bằng ngôn ngữ nào? | Chỉ tiếng Việt | 2026-12-15 |
| D20 | Mã xác thực lưu ở đâu? | Bộ nhớ đệm Redis đã có, tự hết hạn. Không thêm dữ liệu vào database. Mất dữ liệu thì người dùng gửi lại mã | 2026-12-15 |
| D21 | Máy chủ email lỗi khi gửi mã? | Đăng ký hoặc gửi lại vẫn thành công, lần gửi lỗi vẫn tính lượt, người dùng bấm Gửi lại | 2026-12-15 |
| D22 | Mã đã hết hạn hoặc bị hủy mà nhập sai mật khẩu hoặc sai mã thì báo gì? | Xét mật khẩu và mã trước: sai báo M8, đúng cả hai mới báo M9 | 2026-12-15 |
| D23 | Đăng ký, xác thực, gửi lại bằng email của tài khoản bị khóa? | Báo M14 "Tài khoản này đã bị khóa. Vui lòng đăng ký bằng tài khoản khác." | 2026-12-15 |
| D24 | Nơi lưu mã mất dữ liệu, không còn mã để so: báo gì? | Đúng mật khẩu: M9 để người dùng gửi lại. Sai mật khẩu: M8 | 2026-12-15 |
| D25 | Nơi lưu mã không truy cập được (máy chủ đang tắt)? | Đăng ký, xác thực, gửi lại báo M15 "Đã có lỗi xảy ra. Vui lòng thử lại sau.", không đổi gì; đăng ký không tạo tài khoản. Cách dự phòng khi nơi lưu mã lỗi để ADR và task kỹ thuật riêng | 2026-12-16 |
| D26 | Nơi lưu mã tắt: báo M15 trước hay sau kiểm tra tài khoản? | Trước: mọi đăng ký, xác thực, gửi lại báo M15, kể cả email đã có tài khoản hoặc bị khóa | 2026-12-16 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-15 | kelangthang | Tạo mới |
| 2 | 2026-12-15 | kelangthang | Bỏ luồng đăng ký lại email chưa xác thực: mọi email đã có tài khoản báo M6 (D6, D7). Đánh lại số R, AC |
| 3 | 2026-12-15 | kelangthang | Ngoài phạm vi: thêm xem sân, cơ sở khi chưa xác thực |
| 4 | 2026-12-15 | kelangthang | Sửa theo review vòng 1: thứ tự M8/M9 (R15, D22), tài khoản bị khóa báo M14 (D23), AC-16 kiểm lần gửi lỗi tính lượt, chữ cái mật khẩu chỉ a–z (R3), mất dữ liệu mã (D24). Mở C1. Đưa số về 001, status về in-review |
| 5 | 2026-12-16 | kelangthang | Chốt C1: nơi lưu mã không truy cập được báo M15 (D25) |
| 6 | 2026-12-16 | kelangthang | Sửa theo review vòng 2: M15 báo trước mọi kiểm tra tài khoản (R20, AC-21, D26). Duyệt |
