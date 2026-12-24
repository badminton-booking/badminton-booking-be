---
id: US-FAVORITE-001
title: Cơ sở yêu thích
cluster: FAVORITE
status: approved
author: white230906
depends_on: []
touches_db: false
updated: 2026-12-14
---

# US-FAVORITE-001: Cơ sở yêu thích

## 1. User story

- Là **khách hàng**, tôi đánh dấu yêu thích một cơ sở, để lần sau đặt sân không phải tìm từ đầu.
- Là **khách hàng**, tôi bỏ yêu thích một cơ sở, để danh sách chỉ còn cơ sở tôi quan tâm.
- Là **khách hàng**, tôi xem danh sách cơ sở mình đã thích, để chọn cơ sở cần đặt.

## 2. Ví dụ

| Tình huống | Đầu vào | Kết quả |
| --- | --- | --- |
| Thêm | An đang thích 0 cơ sở, thích "Sân Cầu Lông Quận 7" | Danh sách của An có 1 cơ sở |
| Thêm trùng | An thích "Sân Cầu Lông Quận 7" lần thứ 2 | Báo M3, danh sách vẫn 1 cơ sở |
| Thứ tự | An thích A lúc 08:00, B lúc 09:00 | Danh sách: B rồi A |
| Tạm ngưng | An thích 3 cơ sở, 1 cơ sở tạm ngưng | Vẫn thấy 3 cơ sở, 1 cái ghi "tạm ngưng" |

## 3. Thông tin của cơ sở trong danh sách yêu thích

| Trường | Ý nghĩa | Ví dụ | Bắt buộc | Dev / QC |
| --- | --- | --- | --- | --- |
| Tên | Tên cơ sở | Sân Cầu Lông Quận 7 | Có | [ ] Dev [ ] QC |
| Địa chỉ | Số nhà và đường, quận, tỉnh | 12 Nguyễn Văn Linh, Quận 7, TP.HCM | Có | [ ] Dev [ ] QC |
| Ảnh | Ảnh bìa của cơ sở | 1 ảnh | Không (cơ sở chưa có ảnh bìa) | [ ] Dev [ ] QC |
| Dấu tạm ngưng | Cơ sở đang tạm ngưng | tạm ngưng | Có | [ ] Dev [ ] QC |

## 4. Trạng thái

Không áp dụng: một cơ sở chỉ là đang được khách thích hoặc không.

## 5. Quy tắc

| # | Quy tắc | Ví dụ / ghi chú | Dev / QC |
| --- | --- | --- | --- |
| **Ai được dùng** | | | |
| R1 | Chỉ tài khoản đã xác thực và có vai trò khách hàng được thêm, bỏ, xem | Chủ sân, staff vẫn giữ vai trò khách hàng nên dùng được. Tài khoản chỉ có vai trò admin: cả 3 chức năng bị từ chối (ADR-009) | [ ] Dev [ ] QC |
| R2 | Mỗi người chỉ xem và sửa danh sách của chính mình | An thích 3, Bình thích 0: Bình thấy 0 | [ ] Dev [ ] QC |
| **Thêm và bỏ** | | | |
| R3 | Yêu thích theo cơ sở, không theo từng sân | Cơ sở có 6 sân: thích 1 lần, danh sách tăng 1 dòng | [ ] Dev [ ] QC |
| R4 | Chỉ thêm được cơ sở đang hoạt động | 5 trường hợp không thêm được: nháp, chờ duyệt, bị từ chối, tạm ngưng, đã xóa | [ ] Dev [ ] QC |
| R5 | Thêm cơ sở đã có trong danh sách thì báo lỗi | Thích 2 lần: lần 2 báo M3, danh sách có 1 dòng | [ ] Dev [ ] QC |
| R6 | Bỏ cơ sở không có trong danh sách thì báo lỗi | Bỏ thích 2 lần: lần 2 báo M4 | [ ] Dev [ ] QC |
| R7 | Không giới hạn số cơ sở được thích | Thích 101 cơ sở: cả 101 lần đều thành công | [ ] Dev [ ] QC |
| **Danh sách** | | | |
| R8 | Cơ sở tạm ngưng vẫn hiện, có dấu "tạm ngưng", và bỏ thích được | Thích 3, 1 cái tạm ngưng: thấy 3 | [ ] Dev [ ] QC |
| R9 | Cơ sở đã bị xóa không hiện | Thích 3, 1 cái bị xóa: thấy 2 | [ ] Dev [ ] QC |
| R10 | Lần thích gần nhất đứng đầu; bỏ rồi thích lại thì lên đầu | Thích A, B, bỏ A, thích lại A: thứ tự A, B | [ ] Dev [ ] QC |
| R11 | Phân trang: mặc định 10, tối đa 100 cơ sở mỗi trang. Danh sách cho biết tổng số cơ sở đã thích, không tính cơ sở đã xóa | Thích 25: tổng 25, trang 1 có 10, trang 3 có 5 | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

| # | Trường hợp | Người dùng thấy | Dev / QC |
| --- | --- | --- | --- |
| M1 | Chưa đăng nhập mà thêm, bỏ hoặc xem | Vui lòng đăng nhập | [ ] Dev [ ] QC |
| M2 | Không phải khách hàng đã xác thực mà thêm, bỏ hoặc xem | Bạn không có quyền dùng tính năng này | [ ] Dev [ ] QC |
| M3 | Thêm cơ sở đã có trong danh sách | Cơ sở đã có trong danh sách yêu thích | [ ] Dev [ ] QC |
| M4 | Bỏ cơ sở không có trong danh sách | Cơ sở không có trong danh sách yêu thích | [ ] Dev [ ] QC |
| M5 | Thêm cơ sở không tồn tại hoặc không hoạt động | Cơ sở không tồn tại hoặc không hoạt động | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình | Ai | Nội dung chính | Hiện trạng |
| --- | --- | --- | --- |
| Xem cơ sở | Khách hàng | Nút thích, bỏ thích | Chưa có (chưa có chức năng tìm và xem cơ sở) |
| Cơ sở yêu thích | Khách hàng | Danh sách cơ sở đã thích, nút bỏ thích | Chưa có |

## 8. Tiêu chí nghiệm thu

| # | Tiêu chí | Quy tắc | Dev / QC |
| --- | --- | --- | --- |
| AC-01 | Khách thích cơ sở có 6 sân, mở danh sách: thấy 1 dòng đủ tên, địa chỉ, ảnh bìa | R3 | [ ] Dev [ ] QC |
| AC-02 | Chưa đăng nhập, thử thêm, bỏ, xem: cả 3 báo M1 | R1 | [ ] Dev [ ] QC |
| AC-03 | Tài khoản chỉ có vai trò admin thử thêm, bỏ, xem: cả 3 báo M2. Tài khoản chủ sân và tài khoản staff (kèm vai trò khách hàng) làm 3 thao tác đó: đều được | R1 | [ ] Dev [ ] QC |
| AC-04 | An thích 3 cơ sở, Bình mở danh sách của mình: thấy 0 cơ sở | R2 | [ ] Dev [ ] QC |
| AC-05 | Thêm lần lượt cơ sở nháp, chờ duyệt, bị từ chối, tạm ngưng, đã xóa và một cơ sở không tồn tại: cả 6 báo M5 | R4 | [ ] Dev [ ] QC |
| AC-06 | Thích cùng một cơ sở 2 lần: lần 2 báo M3, danh sách có 1 dòng | R5 | [ ] Dev [ ] QC |
| AC-07 | Bỏ thích một cơ sở đang thích: danh sách giảm 1. Bỏ lần nữa: báo M4 | R6 | [ ] Dev [ ] QC |
| AC-08 | Thích lần lượt 101 cơ sở: cả 101 thành công, danh sách ghi tổng 101 | R7 | [ ] Dev [ ] QC |
| AC-09 | Cơ sở đã thích bị tạm ngưng: vẫn hiện, có dấu "tạm ngưng", bỏ thích được | R8 | [ ] Dev [ ] QC |
| AC-10 | Cơ sở đã thích bị xóa, mở danh sách: không còn dòng đó, tổng giảm 1 | R9 | [ ] Dev [ ] QC |
| AC-11 | Thích A, rồi B, bỏ A, thích lại A, mở danh sách: A đứng trước B | R10 | [ ] Dev [ ] QC |
| AC-12 | Thích 25 cơ sở: trang 1 có 10, trang 3 có 5. Có 101 cơ sở, xin 200 mỗi trang: trang 1 có 100 | R11 | [ ] Dev [ ] QC |
| AC-13 | Khách chưa thích cơ sở nào mở danh sách: danh sách rỗng, không báo lỗi | R2 | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp | Xử lý | Dev / QC |
| --- | --- | --- |
| Bấm thích 2 lần, hoặc 2 thiết bị cùng thích một lúc | 1 lần thành công, lần kia báo M3; danh sách có 1 dòng | [ ] Dev [ ] QC |
| Bấm bỏ thích 2 lần, hoặc 2 thiết bị cùng bỏ một lúc | 1 lần thành công, lần kia báo M4 | [ ] Dev [ ] QC |
| Gửi lại do mất mạng sau khi đã thích được | Báo M3; màn hình coi như cơ sở đã được thích | [ ] Dev [ ] QC |
| Cơ sở bị xóa rồi khách bỏ thích | Báo M4 vì không còn trong danh sách | [ ] Dev [ ] QC |
| Bỏ thích cơ sở đang tạm ngưng rồi thích lại | Báo M5 cho tới khi cơ sở hoạt động lại | [ ] Dev [ ] QC |
| Tài khoản bị khóa hoặc bị gỡ vai trò khách hàng khi còn đang đăng nhập | Báo M2, chậm nhất 1 phút sau khi khóa hoặc gỡ | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Thông báo.
- Gợi ý cơ sở.
- Thống kê lượt thích.
- Cho biết một cơ sở đã được thích hay chưa khi xem cơ sở: thuộc US xem cơ sở (chưa viết).
- Cơ sở đang hoạt động quay về nháp, chờ duyệt, bị từ chối: thuộc US cơ sở (chưa viết).

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| # | Câu hỏi | Gợi ý trả lời |
| --- | --- | --- |

## 12. Đã chốt

| # | Câu hỏi | Quyết định | Ngày |
| --- | --- | --- | --- |
| C1 | Thích cơ sở hay từng sân? | Cơ sở | 2026-12-14 |
| C2 | Ai xem, sửa được danh sách? | Chỉ chính chủ | 2026-12-14 |
| C3 | Thêm cơ sở đã thích? | Báo lỗi đã thích | 2026-12-14 |
| C4 | Cơ sở tạm ngưng hoặc bị xóa? | Tạm ngưng vẫn hiện, bị xóa thì ẩn | 2026-12-14 |
| C5 | Thứ tự, phân trang? | Lần thích gần nhất trước, mặc định 10, tối đa 100 | 2026-12-14 |
| C6 | Vai trò nào được dùng? | Chỉ khách hàng đã xác thực | 2026-12-14 |
| C7 | Một tài khoản có nhiều vai trò không? | Có. Chủ sân, staff vẫn giữ vai trò khách hàng; admin dùng tài khoản riêng (ADR-009) | 2026-12-14 |
| C8 | Bỏ cơ sở chưa thích? | Báo lỗi chưa thích | 2026-12-14 |
| C9 | Được thích cơ sở trạng thái nào? | Chỉ đang hoạt động | 2026-12-14 |
| C10 | Mỗi dòng hiện gì? | Tên, địa chỉ, ảnh | 2026-12-14 |
| C11 | Giới hạn số cơ sở? | Không giới hạn | 2026-12-14 |
| C12 | Ai cho biết cơ sở đã thích chưa? | US xem cơ sở | 2026-12-14 |
| C13 | Thành chủ sân có bị gỡ vai trò khách hàng không? | Không (ADR-009) | 2026-12-14 |
| C14 | Khóa hoặc đổi vai trò có hiệu lực khi nào? | Chậm nhất 1 phút | 2026-12-14 |
| C15 | Cơ sở quay về nháp, chờ duyệt, bị từ chối thì sao? | US cơ sở quyết | 2026-12-14 |

## Change Log

| Version | Ngày | Ai | Thay đổi |
| --- | --- | --- | --- |
| 1 | 2026-12-14 | white230906 | Tạo mới |
| 2 | 2026-12-14 | white230906 | Sửa theo review vòng 1: AC-12, mục 9, mục 10, C13–C15 |
| 3 | 2026-12-14 | white230906 | Một tài khoản nhiều vai trò (ADR-009): R1, AC-03, C7, C13, mục 9, mục 10. Thêm tổng số (R11), cơ sở không tồn tại (AC-05) |
