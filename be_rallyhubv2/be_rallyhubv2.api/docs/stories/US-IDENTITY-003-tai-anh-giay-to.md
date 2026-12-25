---
id: US-IDENTITY-003
title: Tải ảnh giấy tờ để xin làm chủ sân
cluster: IDENTITY
status: approved
author: kelangthang
depends_on: [US-IDENTITY-001]
touches_db: true
updated: 2026-12-25
---

# US-IDENTITY-003: Tải ảnh giấy tờ để xin làm chủ sân

## 1. User story

- Là **khách hàng**, tôi tải ảnh CCCD mặt trước, CCCD mặt sau và giấy phép kinh doanh, để dùng trong đơn xin làm chủ sân (US-IDENTITY-004).
- Là **khách hàng**, tôi muốn ảnh giấy tờ của mình được giữ riêng tư, để người lạ không xem được.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Tải đủ giấy tờ | An tải 3 lần: CCCD mặt trước 2 MB, CCCD mặt sau 2 MB, giấy phép 3 MB | Nhận 3 mã ảnh. Đã dùng 3 trên 20 lượt |
| Ảnh quá nặng | An tải ảnh CCCD 6 MB | Báo M5, không có mã ảnh, không tính lượt |
| Tệp giả ảnh | An đổi tên "virus.exe" thành "cccd.jpg" rồi tải | Báo M4, không có mã ảnh, không tính lượt |
| Hết lượt | An tải ảnh thứ 1 lúc 08:00 ngày 1, ảnh thứ 20 lúc 10:00. Tải tiếp lúc 15:00 | Báo M7. Từ 08:00 ngày 2 tải được, đếm lại từ 0 |

## 3. Thông tin khi tải ảnh

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Ảnh | Ảnh chụp giấy tờ, mỗi lần tải 1 ảnh | cccd-truoc.jpg, 2 MB | Có | [ ] Dev [ ] QC |
| Loại giấy tờ | 1 trong 3: CCCD mặt trước, CCCD mặt sau, giấy phép kinh doanh | CCCD mặt trước | Có | [ ] Dev [ ] QC |
| Mã ảnh | Khách nhận sau khi tải thành công, dùng khi gửi đơn. Không phải đường link | 1 mã cho mỗi ảnh | Có (hệ thống tạo) | [ ] Dev [ ] QC |

## 4. Trạng thái

| Trạng thái | Khi nào | Chuyển sang được |
| --- | --- | --- |
| Chưa dùng | Vừa tải xong (R7) | Đã gắn với đơn: khi khách gửi đơn (US-IDENTITY-004) |
| Đã gắn với đơn | Khách gửi đơn dùng ảnh này | Không chuyển. Ảnh giữ cùng đơn |

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được tải** | | | |
| R1 | Phải đăng nhập và có quyền gửi đơn xin làm chủ sân. Vai trò khách hàng có quyền này. Tài khoản chỉ có vai trò admin không có (ADR-009) | Chưa đăng nhập: M1. Tài khoản admin: M2 | [ ] Dev [ ] QC |
| R2 | Người đang có đơn chờ duyệt hoặc đã là chủ sân vẫn tải được ảnh. Việc chặn gửi đơn thuộc US-IDENTITY-004 | An có 1 đơn chờ duyệt, tải 1 ảnh: nhận 1 mã ảnh | [ ] Dev [ ] QC |
| **Ảnh được nhận** | | | |
| R3 | Mỗi lần tải đúng 1 ảnh và chọn đúng 1 trong 3 loại giấy tờ | Đủ bộ giấy tờ là 3 lần tải. Không chọn loại: M6 | [ ] Dev [ ] QC |
| R4 | Chỉ nhận ảnh JPG, PNG, WEBP. Nội dung tệp phải thật sự là ảnh loại đó, không chỉ dựa vào tên tệp | "cccd.heic", "cccd.pdf", "virus.exe" đổi tên thành "cccd.jpg": cả 3 báo M4 | [ ] Dev [ ] QC |
| R5 | Mỗi ảnh tối đa 5 MB (5.000.000 byte). Tệp rỗng coi như chưa chọn ảnh | 5.000.000 byte: được. 5.000.001 byte: M5. 0 byte: M3 | [ ] Dev [ ] QC |
| **Riêng tư** | | | |
| R6 | Ảnh lưu ở chế độ riêng tư, không có đường link công khai. Kết quả tải chỉ có mã ảnh, không có đường link | Tải 1 ảnh: nhận 1 mã, 0 đường link | [ ] Dev [ ] QC |
| R7 | Hệ thống nhớ ai đã tải và loại giấy tờ của từng ảnh, để US-IDENTITY-004 chỉ nhận ảnh của chính người gửi đơn | An tải 2 ảnh, Bình tải 1 ảnh: 2 ảnh thuộc An, 1 ảnh thuộc Bình | [ ] Dev [ ] QC |
| **Tải nhiều lần** | | | |
| R8 | Tải lại cùng loại giấy tờ thì có mã ảnh mới. Ảnh cũ không bị ghi đè | Tải CCCD mặt trước 2 lần: 2 mã khác nhau, tính 2 lượt | [ ] Dev [ ] QC |
| R9 | Mỗi người tải tối đa 20 ảnh trong 24 giờ, tính chung cả 3 loại. 24 giờ tính từ lần tải thành công đầu tiên, hết 24 giờ đếm lại từ 0 | Ảnh 1 lúc 08:00 ngày 1, ảnh 20 lúc 10:00. 15:00 tải: M7. 08:00 ngày 2: tải được | [ ] Dev [ ] QC |
| R10 | Chỉ lần tải thành công mới tính lượt | 5 lần báo M4 và 2 lần thành công: tính 2 lượt | [ ] Dev [ ] QC |
| **Lỗi** | | | |
| R11 | Kiểm theo thứ tự: đăng nhập và quyền, loại giấy tờ và ảnh, số lượt, rồi mới lưu ảnh | Đã hết 20 lượt mà tải ảnh 6 MB: M5, không phải M7 | [ ] Dev [ ] QC |
| R12 | Nơi lưu ảnh gặp lỗi: báo M8, không có mã ảnh, không tính lượt | Đã dùng 3 lượt, lỗi 1 lần: vẫn là 3 lượt | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập | Bạn chưa đăng nhập. (câu đã có) | [ ] Dev [ ] QC |
| M2 | Không có quyền gửi đơn xin làm chủ sân | Bạn không có quyền thực hiện thao tác này. (câu đã có) | [ ] Dev [ ] QC |
| M3 | Không chọn ảnh hoặc tệp rỗng | Vui lòng chọn ảnh. | [ ] Dev [ ] QC |
| M4 | Tệp không phải ảnh JPG, PNG, WEBP (R4) | Chỉ nhận ảnh JPG, PNG hoặc WEBP. | [ ] Dev [ ] QC |
| M5 | Ảnh nặng hơn 5 MB | Ảnh tối đa 5 MB. | [ ] Dev [ ] QC |
| M6 | Không chọn loại giấy tờ, hoặc loại không nằm trong 3 loại | Vui lòng chọn loại giấy tờ. | [ ] Dev [ ] QC |
| M7 | Đã tải đủ 20 ảnh trong 24 giờ (R9) | Bạn đã tải quá nhiều ảnh. Vui lòng thử lại sau. | [ ] Dev [ ] QC |
| M8 | Nơi lưu ảnh gặp lỗi (R12) | Đã có lỗi xảy ra. Vui lòng thử lại sau. (câu đã có) | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Đăng ký làm chủ sân | Khách hàng | 3 ô ảnh: CCCD mặt trước, CCCD mặt sau, giấy phép kinh doanh. Chọn ảnh ở ô nào thì tải ngay với loại của ô đó. Ảnh xem trước lấy từ máy của khách | Chưa có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | An tải lần lượt CCCD mặt trước (JPG), CCCD mặt sau (PNG), giấy phép (WEBP), mỗi ảnh 2 MB: cả 3 thành công, nhận 3 mã ảnh khác nhau | R3, R4 | [ ] Dev [ ] QC |
| AC-02 | Chưa đăng nhập mà tải ảnh: M1. Tài khoản chỉ có vai trò admin tải ảnh: M2 | R1 | [ ] Dev [ ] QC |
| AC-03 | Người đang có 1 đơn chờ duyệt tải 1 ảnh, chủ sân (kèm vai trò khách hàng) tải 1 ảnh: cả 2 thành công | R2 | [ ] Dev [ ] QC |
| AC-04 | Tải khi không chọn loại giấy tờ, rồi với loại "bằng lái xe": cả 2 báo M6 | R3 | [ ] Dev [ ] QC |
| AC-05 | Tải "cccd.heic", "cccd.pdf", và một tệp chương trình đổi tên thành "cccd.jpg": cả 3 báo M4 | R4 | [ ] Dev [ ] QC |
| AC-06 | Tải ảnh đúng 5.000.000 byte: thành công. Ảnh 5.000.001 byte: M5. Tệp 0 byte: M3. Không gửi tệp nào: M3 | R5 | [ ] Dev [ ] QC |
| AC-07 | Tải 1 ảnh: kết quả có mã ảnh, không có đường link nào. Trong trang quản lý của nơi lưu ảnh, ảnh ở chế độ riêng tư; mở địa chỉ ảnh không có chữ ký bằng trình duyệt ẩn danh thì không xem được | R6 | [ ] Dev [ ] QC |
| AC-08 | An tải CCCD mặt trước và mặt sau, Bình tải giấy phép: hệ thống ghi đúng người tải và loại của cả 3 ảnh. Chỉ kiểm bằng test tự động | R7 | [ ] Dev [ ] QC |
| AC-09 | An tải CCCD mặt trước 2 lần: nhận 2 mã khác nhau, ảnh lần 1 vẫn còn ở nơi lưu ảnh | R8 | [ ] Dev [ ] QC |
| AC-10 | An tải 20 ảnh từ 08:00 đến 10:00, gồm cả 3 loại: cả 20 thành công. Ảnh 21 lúc 15:00: M7. Cùng lúc đó Bình tải 1 ảnh: thành công. 08:00 hôm sau An tải: thành công | R9 | [ ] Dev [ ] QC |
| AC-11 | An tải sai định dạng 5 lần (M4), rồi tải 20 ảnh đúng: cả 20 thành công. Tải ảnh đúng tiếp theo: M7 | R9, R10 | [ ] Dev [ ] QC |
| AC-12 | Đã dùng hết 20 lượt, tải ảnh 6 MB: M5. Tải ảnh 2 MB: M7 | R11 | [ ] Dev [ ] QC |
| AC-13 | Đã tải 19 ảnh. Làm nơi lưu ảnh lỗi, tải 1 ảnh: M8, không có mã ảnh. Cho nơi lưu ảnh chạy lại, tải 1 ảnh: thành công | R10, R12 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm tải 2 lần cùng một ảnh | 2 mã ảnh khác nhau, tính 2 lượt (R8). Màn hình dùng mã nhận sau cùng | [ ] Dev [ ] QC |
| Mất mạng sau khi ảnh đã lưu, khách tải lại | Có mã ảnh mới, tính thêm 1 lượt. Ảnh trước thành ảnh thừa | [ ] Dev [ ] QC |
| Đã tải 19 ảnh, 2 thiết bị cùng tải 1 ảnh một lúc | 1 lần thành công, lần kia báo M7. Tổng 20 ảnh | [ ] Dev [ ] QC |
| Tệp rất nặng, vd 50 MB | Màn hình kiểm dung lượng trước khi gửi và báo M5. Gửi thẳng tới hệ thống cũng bị từ chối, không có mã ảnh, không tính lượt | [ ] Dev [ ] QC |
| 2 người cùng tải một lúc | Cả 2 thành công, lượt tính riêng từng người | [ ] Dev [ ] QC |
| Tài khoản bị khóa khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau khi khóa. Ảnh đã tải vẫn được giữ | [ ] Dev [ ] QC |
| Tải ảnh xong nhưng không gửi đơn | Ảnh vẫn được giữ ở trạng thái chưa dùng. Dọn ảnh thừa thuộc US khác | [ ] Dev [ ] QC |
| Ảnh đúng định dạng nhưng không phải giấy tờ (vd ảnh con mèo) | Vẫn tải được. Admin xem và từ chối đơn (US-IDENTITY-009) | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Xem lại ảnh đã tải bằng đường link có hạn 5 phút: thuộc US-IDENTITY-005, US-IDENTITY-007 dùng lại.
- Gửi đơn, kiểm đủ ảnh, kiểm ảnh có thuộc người gửi đơn: US-IDENTITY-004.
- Xóa ảnh, dọn ảnh thừa: US khác, chưa viết.
- Đọc chữ trên giấy tờ, kiểm giấy tờ thật hay giả, kiểm ảnh có mờ không.
- Nhận ảnh HEIC, tệp PDF.
- Ảnh đại diện, ảnh cơ sở, ảnh logo chủ sân.

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| D1 | Loại và dung lượng ảnh? | JPG, PNG, WEBP, tối đa 5 MB mỗi ảnh. Không nhận HEIC | 2026-12-25 |
| D2 | Mỗi lần tải mấy ảnh? | 1 ảnh, khách chọn loại giấy tờ khi tải | 2026-12-25 |
| D3 | Giới hạn số lần tải? | 20 ảnh mỗi người trong 24 giờ | 2026-12-25 |
| D4 | Giấy tờ nào bắt buộc? | CCCD 2 mặt bắt buộc, giấy phép kinh doanh không bắt buộc. Kiểm khi gửi đơn (US-IDENTITY-004) | 2026-12-25 |
| D5 | Nộp lại đơn có dùng ảnh cũ không? Giữ ảnh bao lâu? | Phải tải ảnh mới. Ảnh giữ cùng đơn, dọn ảnh thừa để US khác | 2026-12-25 |
| D6 | Ảnh giấy tờ riêng tư thế nào? | Lưu riêng tư, chỉ người đã tải và admin có quyền duyệt xin được đường link xem, hạn 5 phút | 2026-12-25 |
| D7 | Phần xem ảnh thuộc US nào? | US-IDENTITY-005. US này chỉ tải ảnh | 2026-12-25 |
| D8 | 24 giờ của giới hạn 20 ảnh đếm thế nào? | Từ lần tải thành công đầu tiên, hết 24 giờ đếm lại từ 0 | 2026-12-25 |
| D9 | Người đang có đơn chờ duyệt hoặc đã là chủ sân có tải ảnh được không? | Được. Chặn ở bước gửi đơn (US-IDENTITY-004) | 2026-12-25 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-25 | kelangthang | Tạo mới |
| 2 | 2026-12-25 | kelangthang | Đổi hạn link xem ảnh từ 60 giây thành 5 phút (mục 10, D6), theo D4 của US-IDENTITY-005. Không đổi chức năng tải ảnh |
| 3 | 2026-12-25 | kelangthang | Thêm mục Flow bên dưới. Không đổi chức năng tải ảnh |

## Flow

```text
Khách               API RallyHub                          Cloudinary
  |                      |                                        |
  |--- ảnh + loại ------>|                                        |
  |                      |                                        |
  |                      |-- 1. Đăng nhập, có quyền gửi đơn?      |
  |<-- M1, M2 -----------|   không                                |
  |                      |                                        |
  |                      |-- 2. Đúng loại giấy tờ, đúng là ảnh,   |
  |                      |      tối đa 5 MB?                      |
  |<-- M3, M4, M5, M6 ---|   không                                |
  |                      |                                        |
  |                      |-- 3. Chưa đủ 20 ảnh / 24 giờ?          |
  |<-- M7 ---------------|   không                                |
  |                      |                                        |
  |                      |--- 4. tải lên, riêng tư -------------->|
  |                      |<-- mã lưu trữ, hoặc lỗi ---------------|
  |<-- M8 ---------------|   lỗi: không tính lượt                 |
  |                      |                                        |
  |                      |-- 5. KHÓA theo người tải,              |
  |                      |      kiểm lại: chưa đủ 20 ảnh?         |
  |                      |--- không: xóa ảnh vừa tải ------------>|
  |<-- M7 ---------------|   không tính lượt                      |
  |                      |                                        |
  |                      |-- 6. Lưu người tải + loại giấy tờ      |
  |                      |      + chưa dùng, tính 1 lượt,         |
  |                      |      MỞ KHÓA                           |
  |<-- mã ảnh -----------|   không trả đường link                 |
  |                      |                                        |
```

Vì sao kiểm lượt 2 lần:

- Bước 3 chặn sớm, đã hết lượt thì không tải ảnh lên Cloudinary.
- Bước 5 chặn 2 điện thoại cùng tải khi đang có 19 ảnh. Máy thứ nhất lưu thành 20. Máy thứ hai chờ mở khóa, đọc thấy 20, xóa ảnh vừa tải và báo M7.
- Khóa sau khi tải lên xong, để không giữ khóa trong lúc chờ Cloudinary. Khóa theo từng người, An không làm Bình phải chờ.
