---
id: US-IDENTITY-002
title: Quên mật khẩu và đổi mật khẩu
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-001]
touches_db: false
updated: 2026-12-23
---

# US-IDENTITY-002: Quên mật khẩu và đổi mật khẩu

## 1. User story

- Là **người dùng quên mật khẩu**, tôi nhận mã qua email và đặt mật khẩu mới, để vào lại được tài khoản.
- Là **người đăng ký nhưng chưa xác thực**, tôi đặt lại mật khẩu bằng mã gửi về email của mình, để dùng được tài khoản dù quên mật khẩu hoặc bị người khác đăng ký trước.
- Là **người dùng đăng nhập bằng Google**, tôi đặt mật khẩu qua Quên mật khẩu, để đăng nhập được bằng cả hai cách.
- Là **người dùng đang đăng nhập**, tôi đổi mật khẩu, để bảo vệ tài khoản và đăng xuất các thiết bị khác.

Áp dụng cho mọi vai trò: khách hàng, chủ sân, nhân viên sân, admin.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Quên mật khẩu | 08:00 An nhập an@gmail.com | Email chứa mã 6 chữ số (vd 731204), dùng được tới 08:15 |
| Đặt lại | 08:05 nhập an@gmail.com, 731204, "caulong456" | Mật khẩu là "caulong456". Mọi thiết bị của An bị đăng xuất. An về màn Đăng nhập |
| Mã hết hạn | 08:16 mới nhập 731204 | Báo M7, mật khẩu không đổi |
| Bị đăng ký trước | Bình đăng ký an@gmail.com với "binh1234", chưa xác thực. An dùng Quên mật khẩu, đặt "caulong456" | Tài khoản thành đã xác thực. "caulong456" vào được, "binh1234" không vào được |
| Tài khoản Google | binh@gmail.com chỉ đăng nhập bằng Google, dùng Quên mật khẩu, đặt "caulong789" | Đăng nhập được bằng Google và bằng "caulong789" |
| Đổi mật khẩu | An đăng nhập ở điện thoại và máy tính. Trên máy tính đổi "caulong123" thành "caulong456" | Máy tính vẫn đăng nhập, điện thoại bị đăng xuất |

## 3. Thông tin cần nhập

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Email | Tài khoản cần đặt lại mật khẩu. Ở màn Quên mật khẩu và Đặt lại mật khẩu | an@gmail.com | Có | [ ] Dev [ ] QC |
| Mã đặt lại | 6 chữ số gửi qua email. Ở màn Đặt lại mật khẩu | 731204 | Có | [ ] Dev [ ] QC |
| Mật khẩu hiện tại | Mật khẩu đang dùng. Ở màn Đổi mật khẩu | caulong123 | Có | [ ] Dev [ ] QC |
| Mật khẩu mới | Mật khẩu thay thế. Ở màn Đặt lại mật khẩu và Đổi mật khẩu | caulong456 | Có | [ ] Dev [ ] QC |

Ô "Nhập lại mật khẩu mới" do màn hình tự so, không gửi lên máy chủ.

## 4. Trạng thái

Mã đặt lại mật khẩu:

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Còn hiệu lực | Vừa gửi | Đã dùng, Hết hạn, Bị hủy, Bị thay |
| Đã dùng | Đặt lại mật khẩu thành công | Không chuyển. Yêu cầu mã mới |
| Hết hạn | Quá 15 phút từ lúc gửi (R4) | Không chuyển. Yêu cầu mã mới |
| Bị hủy | Sai lần thứ 5 (R9) | Không chuyển. Yêu cầu mã mới |
| Bị thay | Có mã mới (R5) | Không chuyển |

Tài khoản chưa xác thực thành đã xác thực khi đặt lại mật khẩu thành công (R11).

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Yêu cầu mã** | | | |
| R1 | Yêu cầu mã chỉ cần email. Email chuẩn hóa và kiểm định dạng như US-IDENTITY-001 R2 | " An@Gmail.com " là an@gmail.com. "an@" báo M2 | [ ] Dev [ ] QC |
| R2 | Tài khoản đã xác thực, chưa xác thực, hoặc chỉ đăng nhập bằng Google đều nhận được mã | binh@gmail.com (Google) nhận được mã | [ ] Dev [ ] QC |
| R3 | Email chưa có tài khoản: báo M3. Tài khoản bị khóa: báo M8. Cả hai không gửi email | chua-co@gmail.com: M3 | [ ] Dev [ ] QC |
| R4 | Mã gồm đúng 6 chữ số, dùng được trong 15 phút từ lúc gửi | Gửi 08:00: lúc 08:14 được, lúc 08:16 báo M7 | [ ] Dev [ ] QC |
| R5 | Mỗi email chỉ có 1 mã đặt lại còn hiệu lực. Yêu cầu mã mới thì mã cũ hết hiệu lực và số lần sai về 0 | Mã A lúc 08:00, mã B lúc 08:02: nhập A báo M6 | [ ] Dev [ ] QC |
| R6 | Hai lần gửi cách nhau ít nhất 60 giây. Tối đa 10 lần trong 24 giờ, tính từ lần gửi đầu tiên, hết 24 giờ đếm lại từ 0. Quá thì báo M4 | Gửi 08:00:00: 08:00:30 báo M4, 08:01:00 gửi được | [ ] Dev [ ] QC |
| R7 | Mã đặt lại và mã xác thực email tách riêng: không dùng thay cho nhau, lượt gửi và số lần sai đếm riêng | Đã gửi mã xác thực 10 lần: vẫn yêu cầu được mã đặt lại | [ ] Dev [ ] QC |
| R8 | Email chứa mã viết bằng tiếng Việt, ghi mã, hạn 15 phút, và dặn bỏ qua nếu không yêu cầu. Máy chủ email lỗi: yêu cầu vẫn thành công, lần gửi lỗi vẫn tính lượt | Lỗi lúc 08:00: vẫn sang màn Đặt lại. 08:01 yêu cầu lại, nhận mã | [ ] Dev [ ] QC |
| **Đặt lại mật khẩu** | | | |
| R9 | Đặt lại cần email, mã, mật khẩu mới. Sai mã hoặc email chưa có tài khoản: báo M6. Lần sai mã thứ 5 thì mã bị hủy | Sai 5 lần đều báo M6. Lần 6 nhập đúng: M7 | [ ] Dev [ ] QC |
| R10 | Xét mã đúng hay sai trước, rồi mới xét hạn. Sai mã: M6. Đúng mã nhưng đã hết hạn, bị hủy hoặc đã dùng: M7. Tài khoản có thật nhưng không còn mã nào để so (chưa từng yêu cầu, hoặc nơi lưu mã mất dữ liệu): M7 | 08:16 nhập sai mã: M6. 08:16 nhập đúng mã: M7. Chưa yêu cầu mã mà đặt lại: M7 | [ ] Dev [ ] QC |
| R11 | Đặt lại thành công thì tài khoản chưa xác thực thành đã xác thực | An chưa xác thực, đặt lại xong: đăng nhập được ngay | [ ] Dev [ ] QC |
| R12 | Đặt lại thành công thì đăng xuất mọi thiết bị, không tự đăng nhập, về màn Đăng nhập | An đang đăng nhập 2 máy: cả 2 bị đăng xuất | [ ] Dev [ ] QC |
| R13 | Mật khẩu mới được trùng mật khẩu đang dùng khi đặt lại | "caulong123" đặt lại thành "caulong123": thành công | [ ] Dev [ ] QC |
| R14 | Tài khoản bị khóa: báo M8, không xét mã, không đổi gì | Bị khóa sau khi nhận mã: M8 | [ ] Dev [ ] QC |
| **Đổi mật khẩu** | | | |
| R15 | Phải đang đăng nhập (chưa: M9) và nhập đúng mật khẩu hiện tại. Xét theo thứ tự: ô nhập thiếu hoặc sai (M15, M5), tài khoản bị khóa (M8), chưa có mật khẩu (M11), sai mật khẩu hiện tại (M10), mật khẩu mới trùng (M12) | "saimatkhau1": M10, mật khẩu không đổi. Bị khóa và sai mật khẩu hiện tại: M8 | [ ] Dev [ ] QC |
| R16 | Tài khoản chưa có mật khẩu (chỉ đăng nhập bằng Google): báo M11 | Bình (Google) đổi mật khẩu: M11 | [ ] Dev [ ] QC |
| R17 | Mật khẩu mới phải khác mật khẩu hiện tại. Trùng: báo M12. Xét sau khi mật khẩu hiện tại đã đúng | "caulong123" đổi thành "caulong123": M12 | [ ] Dev [ ] QC |
| R18 | Đổi thành công thì đăng xuất các thiết bị khác, giữ thiết bị đang dùng | Đổi trên máy tính: điện thoại bị đăng xuất | [ ] Dev [ ] QC |
| **Chung** | | | |
| R19 | Mật khẩu mới theo US-IDENTITY-001 R3: 8 đến 128 ký tự, có ít nhất 1 chữ cái không dấu và 1 chữ số. Sai thì báo M5, không tính là 1 lần sai mã | "cau1" báo M5, mã vẫn dùng được | [ ] Dev [ ] QC |
| R20 | Thiết bị bị đăng xuất mất quyền truy cập chậm nhất 15 phút sau khi mật khẩu đổi | Đổi lúc 08:00: điện thoại phải đăng nhập lại chậm nhất 08:15 | [ ] Dev [ ] QC |
| R21 | Nơi lưu mã không truy cập được: yêu cầu mã và đặt lại mật khẩu báo M14, trước mọi kiểm tra tài khoản, không đổi gì. Đổi mật khẩu vẫn dùng được | Nơi lưu mã tắt, yêu cầu mã cho email chưa có tài khoản: M14, không phải M3 | [ ] Dev [ ] QC |
| R22 | Yêu cầu mã, đặt lại và đổi mật khẩu chịu cùng giới hạn tần suất với đăng nhập: 5 lần mỗi phút cho mỗi địa chỉ mạng. Quá thì báo M16, không xét gì | Lần thứ 6 trong 1 phút: M16. Khi test các AC khác, giãn các lần gọi để không vướng | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Thiếu email | Vui lòng nhập email. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Email sai định dạng hoặc dài quá 320 ký tự | Email không hợp lệ. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Yêu cầu mã cho email chưa có tài khoản | Email chưa được đăng ký. (câu đã có) | [ ] Dev [ ] QC |
| M4 | Yêu cầu mã chưa đủ 60 giây hoặc đã đủ 10 lần trong 24 giờ | Bạn đã yêu cầu mã quá nhiều lần. Vui lòng thử lại sau. (câu đã có) | [ ] Dev [ ] QC |
| M5 | Thiếu mật khẩu mới hoặc mật khẩu mới sai R19 | Mật khẩu phải dài 8 đến 128 ký tự, có ít nhất 1 chữ cái không dấu và 1 chữ số. (câu đã có) | [ ] Dev [ ] QC |
| M6 | Đặt lại với mã sai hoặc email chưa có tài khoản | Email hoặc mã đặt lại mật khẩu không đúng. | [ ] Dev [ ] QC |
| M7 | Đặt lại với mã đúng nhưng đã hết hạn, bị hủy hoặc đã dùng, hoặc không còn mã để so | Mã đặt lại mật khẩu không còn hiệu lực. Vui lòng yêu cầu mã mới. | [ ] Dev [ ] QC |
| M8 | Yêu cầu mã, đặt lại hoặc đổi mật khẩu cho tài khoản bị khóa | Tài khoản này đã bị khóa. (câu đã có) | [ ] Dev [ ] QC |
| M9 | Đổi mật khẩu khi chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M10 | Đổi mật khẩu với mật khẩu hiện tại sai | Mật khẩu hiện tại không đúng. | [ ] Dev [ ] QC |
| M11 | Đổi mật khẩu khi tài khoản chưa có mật khẩu | Tài khoản chưa có mật khẩu. Vui lòng dùng Quên mật khẩu để đặt mật khẩu. | [ ] Dev [ ] QC |
| M12 | Đổi mật khẩu với mật khẩu mới trùng mật khẩu hiện tại | Mật khẩu mới phải khác mật khẩu hiện tại. | [ ] Dev [ ] QC |
| M13 | Thiếu mã, hoặc mã không phải đúng 6 chữ số | Mã xác thực gồm 6 chữ số. (câu đã có) | [ ] Dev [ ] QC |
| M14 | Yêu cầu mã hoặc đặt lại khi nơi lưu mã không truy cập được | Đã có lỗi xảy ra. Vui lòng thử lại sau. (câu đã có) | [ ] Dev [ ] QC |
| M15 | Đổi mật khẩu mà thiếu mật khẩu hiện tại | Vui lòng nhập mật khẩu. (câu đã có) | [ ] Dev [ ] QC |
| M16 | Gọi quá giới hạn tần suất (R22) | Bạn thao tác quá nhanh. Vui lòng chậm lại. (câu đã có) | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đăng nhập | Mọi người | Thêm liên kết "Quên mật khẩu" | BE có. FE cần thêm liên kết |
| Quên mật khẩu | Mọi người | Ô email. Thành công thì sang màn Đặt lại mật khẩu | Chưa có |
| Đặt lại mật khẩu | Mọi người | Ô mã 6 số, mật khẩu mới, nhập lại mật khẩu; giữ email ở màn trước; nút Gửi lại mã (đếm ngược 60 giây). Thành công thì về màn Đăng nhập | Chưa có |
| Đổi mật khẩu | Người đang đăng nhập | Ô mật khẩu hiện tại, mật khẩu mới, nhập lại mật khẩu | Chưa có |
| Email đặt lại mật khẩu | Mọi người | Tiếng Việt, mã 6 chữ số, hạn 15 phút, câu dặn bỏ qua nếu không yêu cầu | Chưa có mẫu email. Chức năng gửi email đã có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Yêu cầu mã cho " An@Gmail.com ": hộp thư an@gmail.com nhận email tiếng Việt có mã 6 chữ số, hạn 15 phút, câu dặn bỏ qua nếu không yêu cầu | R1, R2, R4, R8 | [ ] Dev [ ] QC |
| AC-02 | Nhập đúng mã, đặt "caulong456": về màn Đăng nhập, chưa vào ứng dụng. Đăng nhập "caulong456" vào được, "caulong123" báo "Email hoặc mật khẩu không đúng." | R9, R12 | [ ] Dev [ ] QC |
| AC-03 | Yêu cầu mã lần lượt: thiếu email, email "an@", email 321 ký tự, email chưa có tài khoản, email tài khoản bị khóa. Báo M1, M2, M2, M3, M8. Không email nào được gửi | R1, R3 | [ ] Dev [ ] QC |
| AC-04 | Yêu cầu mã, 30 giây sau yêu cầu lại: M4. Sau 60 giây: nhận mã mới. Nhập mã cũ: M6. Nhập mã mới: thành công | R5, R6 | [ ] Dev [ ] QC |
| AC-05 | Yêu cầu mã 10 lần từ 08:00 tới 10:00 (cách nhau ít nhất 60 giây). Lúc 10:05: M4, không có email mới. Lúc 08:00 hôm sau: nhận mã | R6 | [ ] Dev [ ] QC |
| AC-06 | Tài khoản chưa xác thực có cả mã xác thực và mã đặt lại. Dùng mã xác thực để đặt lại mật khẩu: M6. Sau đó xác thực email bằng mã xác thực: thành công | R7 | [ ] Dev [ ] QC |
| AC-07 | Gửi mã xác thực đủ 10 lần trong 24 giờ, rồi yêu cầu mã đặt lại: nhận mã | R7 | [ ] Dev [ ] QC |
| AC-08 | Tắt máy chủ email, yêu cầu mã: vẫn sang màn Đặt lại. 30 giây sau yêu cầu lại: M4. Bật lại, sau 60 giây yêu cầu lại: nhận mã | R6, R8 | [ ] Dev [ ] QC |
| AC-09 | Nhập sai mã 5 lần: cả 5 báo M6. Lần 6 nhập đúng: M7. Yêu cầu mã mới, nhập mã mới: thành công | R5, R9, R10 | [ ] Dev [ ] QC |
| AC-10 | Mã gửi lúc 08:00. Lúc 08:16 nhập sai mã: M6. Nhập đúng mã: M7. Mật khẩu cũ vẫn đăng nhập được | R4, R10 | [ ] Dev [ ] QC |
| AC-11 | Đặt lại với mã trống, "12a456", "12345": cả 3 báo M13. Đặt lại với email chưa có tài khoản và mã 123456: M6. Đặt lại với email trống: M1, email "an@": M2 | R4, R9 | [ ] Dev [ ] QC |
| AC-12 | Bình đăng ký an@gmail.com với "binh1234", chưa xác thực. An dùng Quên mật khẩu, đặt "caulong456": An đăng nhập được, "binh1234" không vào được. Gửi lại mã xác thực: báo "Email đã được xác thực. Vui lòng đăng nhập." | R2, R11 | [ ] Dev [ ] QC |
| AC-13 | Tài khoản chỉ đăng nhập bằng Google dùng Quên mật khẩu, đặt "caulong789": đăng nhập được bằng "caulong789" và bằng Google | R2 | [ ] Dev [ ] QC |
| AC-14 | An đăng nhập trên 2 máy rồi đặt lại mật khẩu: sau 15 phút cả 2 máy phải đăng nhập lại | R12, R20 | [ ] Dev [ ] QC |
| AC-15 | Đặt lại mật khẩu thành đúng mật khẩu đang dùng: thành công | R13 | [ ] Dev [ ] QC |
| AC-16 | Yêu cầu mã, tài khoản bị khóa, rồi nhập đúng mã: M8. Đổi mật khẩu bằng tài khoản vừa bị khóa: M8 | R14, R15 | [ ] Dev [ ] QC |
| AC-17 | Đặt lại với mật khẩu mới "cau1", "12345678", "abcdefgh", để trống, chuỗi 129 ký tự và đúng mã: cả 5 báo M5. Nhập tiếp "caulong1" với cùng mã: thành công | R19 | [ ] Dev [ ] QC |
| AC-18 | Đổi "caulong123" thành "caulong456" khi đang đăng nhập: thành công. Đăng xuất, đăng nhập "caulong456" vào được, "caulong123" không vào được | R15 | [ ] Dev [ ] QC |
| AC-19 | Đổi mật khẩu khi chưa đăng nhập: M9. Thiếu mật khẩu hiện tại: M15. Sai mật khẩu hiện tại: M10. Mật khẩu mới "cau1": M5. Cả 4 không đổi mật khẩu | R15, R19 | [ ] Dev [ ] QC |
| AC-20 | Tài khoản chỉ đăng nhập bằng Google đổi mật khẩu, nhập mật khẩu hiện tại bất kỳ và mật khẩu mới hợp lệ: M11 | R16 | [ ] Dev [ ] QC |
| AC-21 | Đổi "caulong123" thành "caulong123": M12. Sai mật khẩu hiện tại và mật khẩu mới trùng ô mật khẩu hiện tại: M10 | R15, R17 | [ ] Dev [ ] QC |
| AC-22 | An đăng nhập trên điện thoại và máy tính, đổi mật khẩu trên máy tính. Sau 15 phút: máy tính vẫn dùng được, điện thoại phải đăng nhập lại | R18, R20 | [ ] Dev [ ] QC |
| AC-23 | Tắt nơi lưu mã. Yêu cầu mã cho email có và chưa có tài khoản, đặt lại mật khẩu: đều báo M14, không có email. Đổi mật khẩu: thành công | R21 | [ ] Dev [ ] QC |
| AC-24 | Đổi mật khẩu với mật khẩu hiện tại sai 6 lần trong 1 phút: 5 lần đầu M10, lần 6 M16 | R22 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm yêu cầu mã 2 lần, hoặc 2 thiết bị cùng yêu cầu | 1 lần gửi được mã, lần kia báo M4. Chỉ mã của lần thành công dùng được | [ ] Dev [ ] QC |
| Bấm Đặt lại 2 lần, hoặc mất mạng rồi gửi lại sau khi đã thành công | Lần đầu thành công, lần sau báo M7. Mật khẩu là của lần thành công | [ ] Dev [ ] QC |
| 2 thiết bị cùng đổi mật khẩu một lúc | 1 lần thành công, lần kia báo M10. Mật khẩu là của lần thành công | [ ] Dev [ ] QC |
| Bấm Đổi mật khẩu 2 lần, hoặc mất mạng rồi gửi lại sau khi đã thành công | Lần sau báo M10. Mật khẩu là mật khẩu mới. Màn hình khóa nút trong lúc gửi | [ ] Dev [ ] QC |
| Thiết bị khác đang gia hạn phiên đúng lúc mật khẩu đổi | Thiết bị đó vẫn bị đăng xuất theo R20 | [ ] Dev [ ] QC |
| Người lạ yêu cầu mã cho email của An | An nhận email và bỏ qua. Mật khẩu, thiết bị của An không đổi | [ ] Dev [ ] QC |
| Người lạ yêu cầu mã đủ 10 lần cho email của An | An phải chờ hết 24 giờ mới yêu cầu được mã. An vẫn đăng nhập bằng mật khẩu như thường | [ ] Dev [ ] QC |
| Người lạ nhập sai mã 5 lần làm hủy mã của An | An nhập đúng mã thì báo M7, yêu cầu mã mới | [ ] Dev [ ] QC |
| Nơi lưu mã mất dữ liệu (máy chủ khởi động lại) | Không còn mã để so: báo M7, yêu cầu mã mới. Số lần gửi có thể đếm lại từ 0 | [ ] Dev [ ] QC |
| Đang đăng nhập mà dùng Quên mật khẩu | Như R12: thiết bị này cũng bị đăng xuất | [ ] Dev [ ] QC |
| Tài khoản đã bị xóa (chưa có chức năng xóa) | Yêu cầu mã: M3. Đặt lại: M6 | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Email báo "mật khẩu vừa được đổi".
- Xem danh sách thiết bị đang đăng nhập, đăng xuất từng thiết bị.
- Đăng xuất thiết bị khác ngay lập tức (hiện chậm nhất 15 phút, R20).
- Gỡ liên kết Google, đổi email, sửa hồ sơ. Vì thế tài khoản bị người khác đăng ký trước giữ nguyên họ tên đã nhập.
- Chặn dùng lại các mật khẩu cũ hơn mật khẩu hiện tại.
- Email bằng tiếng Anh.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Tài khoản chưa xác thực đặt lại mật khẩu xong? | Thành đã xác thực | 2026-12-23 |
| D2 | Tài khoản Google chưa có mật khẩu dùng Quên mật khẩu? | Cho đặt mật khẩu | 2026-12-23 |
| D3 | Thiết bị đang đăng nhập? | Đặt lại: đăng xuất tất cả. Đổi: giữ thiết bị đang dùng | 2026-12-23 |
| D4 | Đặt lại xong có tự đăng nhập? | Không, về màn Đăng nhập | 2026-12-23 |
| D5 | Yêu cầu mã cho email chưa có tài khoản? | Báo rõ M3 | 2026-12-23 |
| D6 | Luật của mã đặt lại? | Như mã xác thực email, đếm riêng | 2026-12-23 |
| D7 | Tài khoản Google chưa có mật khẩu vào Đổi mật khẩu? | Báo dùng Quên mật khẩu (M11) | 2026-12-23 |
| D8 | Mật khẩu mới trùng mật khẩu đang dùng? | Chỉ chặn khi đổi mật khẩu | 2026-12-23 |
| D9 | Đổi mật khẩu khi nhiều điều kiện cùng sai? | Thứ tự ở R15: ô nhập, bị khóa, chưa có mật khẩu, sai mật khẩu hiện tại, trùng | 2026-12-23 |
| D10 | Giới hạn số lần sai mật khẩu hiện tại? | Dùng giới hạn tần suất chung của đăng nhập (R22), không có luật riêng | 2026-12-23 |
| D11 | Họ tên của người đăng ký trước? | Giữ nguyên, sửa hồ sơ ngoài phạm vi | 2026-12-23 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-23 | kelangthang | Tạo mới |
| 2 | 2026-12-23 | kelangthang | Sửa theo review vòng 1: thứ tự xét khi đổi mật khẩu, M7 khi không còn mã, giới hạn tần suất (R22), thêm ca và AC |
