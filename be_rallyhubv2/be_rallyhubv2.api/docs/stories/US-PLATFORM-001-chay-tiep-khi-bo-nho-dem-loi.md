---
id: US-PLATFORM-001
title: Ứng dụng vẫn chạy khi bộ nhớ đệm gặp sự cố
cluster: PLATFORM
status: approved
author: kelangthang
depends_on: []
touches_db: false
updated: 2026-12-16
---

# US-PLATFORM-001: Ứng dụng vẫn chạy khi bộ nhớ đệm gặp sự cố

## 1. User story

- Là **người dùng đã đăng nhập** (khách hàng, chủ sân, nhân viên, admin), khi bộ nhớ đệm gặp sự cố tôi vẫn dùng mọi chức năng như bình thường, mỗi lần gọi API chậm hơn bình thường tối đa khoảng 2 giây, để công việc không bị gián đoạn.
- Là **người vận hành** (dev trực hệ thống), tôi xem trang kiểm tra sẵn sàng và nhật ký, để biết lúc nào bộ nhớ đệm hỏng, bị tạm ngắt và hồi phục.
- Là **người vận hành**, khi bộ nhớ đệm sống lại tôi không phải khởi động lại ứng dụng, để hệ thống tự về trạng thái bình thường.

## 2. Ví dụ

"Lần hỏi" là một lần ứng dụng đọc hoặc lưu vào bộ nhớ đệm. Một request có thể hỏi nhiều lần: kiểm quyền hỏi 2 lần (đọc quyền, rồi lưu lại quyền đọc từ dữ liệu gốc).

| Tình huống         | Đầu vào                                                                                                       | Kết quả                                                                                                                                                                                                |
| ------------------ | ------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| Bộ nhớ đệm tắt hẳn | 08:00 bộ nhớ đệm tắt. 08:01 admin xem cấu hình hệ thống                                                       | Thấy đủ 6 cấu hình như lúc bình thường, API trả về trong 2,5 giây                                                                                                                                      |
| Bộ nhớ đệm treo    | 08:00 bộ nhớ đệm vẫn nối nhưng không trả lời. Request xem cấu hình lúc 08:00:10, 08:00:13, 08:00:16, 08:00:20 | Request 1 và 2: hỏi 2 lần, mỗi lần chờ 1 giây rồi lỗi, xong trong khoảng 2 giây (đã 4 lỗi). Request 3: lần hỏi đầu là lỗi thứ 5, tạm ngắt tới 08:00:47, xong trong khoảng 1 giây. Request 4: không chờ |
| Hồi phục           | Tạm ngắt từ 08:00:20. 08:00:40 bộ nhớ đệm sống lại. Request lúc 08:00:55                                      | Request 08:00:55 thử bộ nhớ đệm thành công, hệ thống về bình thường, không khởi động lại ứng dụng                                                                                                      |
| Lỗi lẻ tẻ          | 9 lần hỏi: lỗi, lỗi, lỗi, lỗi, thành công, lỗi, lỗi, lỗi, lỗi                                                 | Không tạm ngắt, vì chưa có 5 lần hỏi lỗi liên tiếp                                                                                                                                                     |

## 3. Thông số vận hành

| Trường                        | Ý nghĩa                                                                            | Ví dụ   | Bắt buộc             | Dev / QC       |
| ----------------------------- | ---------------------------------------------------------------------------------- | ------- | -------------------- | -------------- |
| Số lỗi liên tiếp để tạm ngắt  | Đủ số lần hỏi lỗi liên tiếp này thì tạm ngắt. Khoảng 1 đến 100                     | 5       | Không, mặc định 5    | [ ] Dev [ ] QC |
| Thời gian tạm ngắt            | Thời gian đi thẳng dữ liệu gốc trước khi thử lại bộ nhớ đệm. Khoảng 1 đến 600 giây | 30 giây | Không, mặc định 30   | [ ] Dev [ ] QC |
| Thời gian chờ mỗi lần hỏi     | Hỏi bộ nhớ đệm quá thời gian này thì tính là lỗi. Khoảng 100 đến 30000 ms          | 1000 ms | Không, mặc định 1000 | [ ] Dev [ ] QC |
| Thời gian chờ kết nối lần đầu | Thời gian tối đa chờ nối tới bộ nhớ đệm lần đầu. Khoảng 100 đến 30000 ms           | 2000 ms | Không, mặc định 2000 | [ ] Dev [ ] QC |

## 4. Trạng thái

Trạng thái sử dụng bộ nhớ đệm (một trạng thái chung cho cả ứng dụng):

| Trạng thái  | Khi nào                                              | Chuyển sang được                                                                                                                     |
| ----------- | ---------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------ |
| Bình thường | Ứng dụng vừa khởi động, hoặc lần thử thành công (R5) | Tạm ngắt: đủ số lỗi liên tiếp ở mục 3 (R3)                                                                                           |
| Tạm ngắt    | Đủ số lỗi liên tiếp, hoặc lần thử thất bại           | Đang thử: hết thời gian tạm ngắt và có request tới (R5)                                                                              |
| Đang thử    | Request đầu tiên sau khi hết thời gian tạm ngắt      | Bình thường: thử thành công. Tạm ngắt: thử thất bại (tính lại thời gian tạm ngắt). Tạm ngắt nhưng được thử ngay: lần thử bị hủy (R6) |

## 5. Quy tắc

| #                         | Quy tắc                                                                                                                                                                                                | Ví dụ / ghi chú                                                                                       | Dev / QC       |
| ------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ----------------------------------------------------------------------------------------------------- | -------------- |
| **Người dùng**            |                                                                                                                                                                                                        |                                                                                                       |                |
| R1                        | Bộ nhớ đệm không dùng được (tắt, treo, bị tạm ngắt): mọi chức năng hiện có vẫn trả đúng kết quả như lúc bình thường, bằng cách đọc thẳng dữ liệu gốc. Người dùng không thấy thông báo lỗi nào mới      | Admin xem cấu hình khi bộ nhớ đệm tắt: thấy đủ 6 cấu hình, không báo "Đã có lỗi xảy ra."              | [ ] Dev [ ] QC |
| R2                        | Mỗi lần hỏi chờ tối đa 1 giây, quá thì tính 1 lỗi và dùng dữ liệu gốc. Tắt hẳn thì bị từ chối ngay (D10). Kiểm quyền hỏi 2 lần nên mỗi request chậm thêm tối đa khoảng 2 giây                          | Bộ nhớ đệm treo: request xem cấu hình hỏi 2 lần, xong trong 2,5 giây                                  | [ ] Dev [ ] QC |
| **Tạm ngắt**              |                                                                                                                                                                                                        |                                                                                                       |                |
| R3                        | Đủ 5 lần hỏi lỗi liên tiếp thì tạm ngắt 30 giây (mặc định, đổi được theo R11). Đếm theo lần hỏi, không theo request. Một lần thành công ở giữa thì đếm lại từ 0                                        | Treo: request xem cấu hình thứ 3 làm đủ 5 lỗi. Lỗi 4 lần, thành công 1 lần, lỗi 4 lần: không tạm ngắt | [ ] Dev [ ] QC |
| R4                        | Trong lúc tạm ngắt, request không hỏi bộ nhớ đệm, đi thẳng dữ liệu gốc, không mất 1 giây chờ                                                                                                           | Request thứ 4 khi bộ nhớ đệm treo: xong trong 0,5 giây                                                | [ ] Dev [ ] QC |
| R5                        | Hết 30 giây tạm ngắt: chỉ request đầu tiên được thử hỏi bộ nhớ đệm. Thử thành công thì về Bình thường. Thử thất bại thì tạm ngắt thêm 30 giây. Các request tới trong lúc đang thử đi thẳng dữ liệu gốc | Tạm ngắt 08:00:20. 08:00:55 có 2 request cùng lúc: 1 request thử, 1 request đi thẳng dữ liệu gốc      | [ ] Dev [ ] QC |
| R6                        | Lần thử bị hủy không tính thành công hay thất bại; request tiếp theo được thử ngay, không chờ thêm 30 giây. Chỉ kiểm bằng test tự động (D8)                                                            | Lần thử 08:00:55 bị hủy. Request 08:00:56 được thử                                                    | [ ] Dev [ ] QC |
| **Hồi phục và khởi động** |                                                                                                                                                                                                        |                                                                                                       |                |
| R7                        | Bộ nhớ đệm sống lại thì ứng dụng tự nối lại và dùng lại sau lần thử thành công, không cần khởi động lại ứng dụng                                                                                       | Tắt 08:00, bật 08:05. Lần thử đầu sau 08:05 thành công, từ đó dữ liệu được lưu tạm lại                | [ ] Dev [ ] QC |
| R8                        | Ứng dụng khởi động được khi bộ nhớ đệm đang tắt. Request đầu tiên cần bộ nhớ đệm chờ nối tối đa 2 giây, rồi dùng dữ liệu gốc                                                                           | Tắt bộ nhớ đệm, khởi động ứng dụng: đăng nhập và xem cấu hình được, lần xem đầu xong trong 2,5 giây   | [ ] Dev [ ] QC |
| **Vận hành**              |                                                                                                                                                                                                        |                                                                                                       |                |
| R9                        | Trang kiểm tra sẵn sàng: bộ nhớ đệm lỗi thì vẫn báo sẵn sàng, ở mức giảm chức năng (M1). Dữ liệu gốc lỗi thì báo không sẵn sàng như hiện có                                                            | Bộ nhớ đệm tắt: trang trả 200 "Degraded". Bước kiểm sau khi triển khai không thất bại                 | [ ] Dev [ ] QC |
| R10                       | Nhật ký ghi khi đổi trạng thái (M3, M4, M6) và khi mất hoặc có lại kết nối (M2, M5). Request bị tạm ngắt chặn lại không sinh M3, M4, M6. M2, M5 theo chu kỳ tự nối lại, không theo request (D9)        | 100 request trong lúc tạm ngắt: 0 dòng M3, M4, M6 mới                                                 | [ ] Dev [ ] QC |
| R11                       | 4 thông số ở mục 3 đổi được bằng cấu hình, không sửa code, có hiệu lực sau khi khởi động lại ứng dụng. Giá trị ngoài khoảng thì ứng dụng không khởi động (M7)                                          | Số lỗi = 3: tạm ngắt sau 3 lần hỏi lỗi. Số lỗi = 0: không khởi động                                   | [ ] Dev [ ] QC |

## 6. Thông báo cho người dùng

Người dùng cuối không thấy thông báo mới (R1). Thông báo dưới đây dành cho người vận hành.

| #   | Trường hợp                                                          | Người dùng thấy                                                             | Dev / QC       |
| --- | ------------------------------------------------------------------- | --------------------------------------------------------------------------- | -------------- |
| M1  | Trang kiểm tra sẵn sàng khi bộ nhớ đệm lỗi, dữ liệu gốc bình thường | Mã 200, nội dung "Degraded"                                                 | [ ] Dev [ ] QC |
| M2  | Mất kết nối tới bộ nhớ đệm                                          | Nhật ký mức Cảnh báo: mất kết nối bộ nhớ đệm, kèm loại lỗi và địa chỉ       | [ ] Dev [ ] QC |
| M3  | Chuyển sang Tạm ngắt (R3, R5)                                       | Nhật ký mức Cảnh báo: tạm ngắt bộ nhớ đệm, kèm thời gian tạm ngắt           | [ ] Dev [ ] QC |
| M4  | Chuyển sang Đang thử                                                | Nhật ký mức Thông tin: thử lại bộ nhớ đệm                                   | [ ] Dev [ ] QC |
| M5  | Có lại kết nối tới bộ nhớ đệm                                       | Nhật ký mức Thông tin: bộ nhớ đệm có lại kết nối, kèm địa chỉ               | [ ] Dev [ ] QC |
| M6  | Thử thành công, về Bình thường                                      | Nhật ký mức Thông tin: bộ nhớ đệm hoạt động lại bình thường                 | [ ] Dev [ ] QC |
| M7  | Thông số ở mục 3 ngoài khoảng                                       | Ứng dụng dừng lúc khởi động, báo lỗi cấu hình như các cấu hình khác hiện có | [ ] Dev [ ] QC |

## 7. Ai làm ở đâu (màn hình / kênh)

| Màn hình                                            | Ai                                       | Nội dung chính                          | Hiện trạng                                          |
| --------------------------------------------------- | ---------------------------------------- | --------------------------------------- | --------------------------------------------------- |
| Mọi màn hình cần quyền (hiện có: Cấu hình hệ thống) | Người dùng đã đăng nhập                  | Dùng như bình thường khi bộ nhớ đệm lỗi | Có. Hiện bộ nhớ đệm lỗi thì báo "Đã có lỗi xảy ra." |
| Trang kiểm tra sẵn sàng `/health/ready`             | Người vận hành, bước kiểm sau triển khai | M1                                      | Có. Hiện bộ nhớ đệm lỗi thì trả 503                 |
| Nhật ký ứng dụng (Render)                           | Người vận hành                           | M2–M6                                   | Có nhật ký, chưa có các dòng này                    |
| Cấu hình ứng dụng                                   | Người vận hành                           | 4 thông số mục 3                        | Chưa có                                             |

## 8. Tiêu chí nghiệm thu

| #     | Tiêu chí                                                                                                                                                                                                   | Quy tắc    | Dev / QC       |
| ----- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- | -------------- |
| AC-01 | Admin đăng nhập. Tắt hẳn bộ nhớ đệm. Xem cấu hình hệ thống: thấy đủ danh sách như trước khi tắt, không báo lỗi, xong trong 2,5 giây. Nhật ký có M2                                                         | R1, R2     | [ ] Dev [ ] QC |
| AC-02 | Làm bộ nhớ đệm treo. Xem cấu hình 3 lần liên tiếp: lần 1 và 2 mỗi lần xong trong 2,5 giây, lần 3 xong trong 1,5 giây, cả 3 đúng dữ liệu. Sau lần 3 nhật ký có M3. Lần 4: xong trong 0,5 giây, đúng dữ liệu | R2, R3, R4 | [ ] Dev [ ] QC |
| AC-03 | Cho lỗi 4 lần hỏi, thành công 1 lần, lỗi 4 lần: nhật ký không có M3. Chỉ kiểm bằng test tự động                                                                                                            | R3         | [ ] Dev [ ] QC |
| AC-04 | Đang tạm ngắt, bật lại bộ nhớ đệm. Chờ hết 30 giây, xem cấu hình: nhật ký có M5, M4, rồi M6. Xem tiếp: xong trong 0,5 giây, đúng dữ liệu, nhật ký không có M3 mới                                          | R5, R7     | [ ] Dev [ ] QC |
| AC-05 | Đang tạm ngắt, bộ nhớ đệm vẫn hỏng. Hết 30 giây, xem cấu hình: vẫn đúng dữ liệu, nhật ký có M4 rồi M3. 10 giây sau xem lại: xong trong 0,5 giây, nhật ký không có M4 mới                                   | R5         | [ ] Dev [ ] QC |
| AC-06 | Hết 30 giây tạm ngắt, 2 request tới cùng lúc: nhật ký chỉ có 1 dòng M4, cả 2 trả đúng dữ liệu                                                                                                              | R5         | [ ] Dev [ ] QC |
| AC-07 | Lần thử bị hủy giữa chừng. Gửi request mới ngay: request này được thử, không phải chờ thêm 30 giây. Chỉ kiểm bằng test tự động (R6)                                                                        | R6         | [ ] Dev [ ] QC |
| AC-08 | Tắt bộ nhớ đệm, khởi động ứng dụng: khởi động xong, admin đăng nhập và xem cấu hình được, lần xem đầu xong trong 2,5 giây                                                                                  | R8         | [ ] Dev [ ] QC |
| AC-09 | Tắt bộ nhớ đệm, mở trang kiểm tra sẵn sàng: 200 "Degraded". Tắt dữ liệu gốc: 503 như hiện có                                                                                                               | R9         | [ ] Dev [ ] QC |
| AC-10 | Đang tạm ngắt, gửi 100 request xem cấu hình: cả 100 đúng dữ liệu, nhật ký không có dòng M3, M4, M6 mới                                                                                                     | R10        | [ ] Dev [ ] QC |
| AC-11 | Đặt số lỗi liên tiếp = 3, khởi động lại, làm bộ nhớ đệm treo, xem cấu hình: M3 xuất hiện ở request thứ 2 (lần hỏi lỗi thứ 3). Đặt = 0: ứng dụng không khởi động, có M7                                     | R11        | [ ] Dev [ ] QC |

## 9. Trường hợp cần lưu ý

| Trường hợp                                                           | Xử lý                                                                                                                                          | Dev / QC       |
| -------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------- | -------------- |
| Nhiều request cùng lúc khi đang Bình thường mà bộ nhớ đệm vừa hỏng   | Mỗi lần hỏi lỗi tính 1 lần; đủ số lỗi thì tạm ngắt. Lần hỏi đã bắt đầu trước khi tạm ngắt mà trả về thành công muộn thì không làm hết tạm ngắt | [ ] Dev [ ] QC |
| Nhiều request cùng lúc khi hết thời gian tạm ngắt                    | Chỉ 1 request thử (R5)                                                                                                                         | [ ] Dev [ ] QC |
| Bấm tải lại trang nhiều lần trong lúc tạm ngắt                       | Mỗi lần đều đi thẳng dữ liệu gốc, không chờ, không sinh M3, M4, M6 (R4, R10)                                                                   | [ ] Dev [ ] QC |
| Bộ nhớ đệm treo (nối được nhưng không trả lời) và bộ nhớ đệm tắt hẳn | Cả hai tính là lỗi. Treo thì mỗi lần hỏi mất tối đa 1 giây. Tắt hẳn thì lần hỏi bị từ chối ngay, không xếp hàng chờ nối lại (R2)               | [ ] Dev [ ] QC |
| Bộ nhớ đệm sống lại nhưng mất hết dữ liệu                            | Lần đầu đọc dữ liệu gốc rồi lưu tạm lại, như hiện có                                                                                           | [ ] Dev [ ] QC |
| Admin đổi quyền trong lúc bộ nhớ đệm lỗi                             | Quyền đọc thẳng dữ liệu gốc nên có hiệu lực ngay. Khi bình thường, quyền lưu tạm tối đa 1 phút như hiện có                                     | [ ] Dev [ ] QC |
| Chạy nhiều bản ứng dụng cùng lúc                                     | Mỗi bản đếm lỗi và tạm ngắt riêng. Hiện chỉ chạy 1 bản                                                                                         | [ ] Dev [ ] QC |
| Đổi thông số khi ứng dụng đang chạy                                  | Chỉ có hiệu lực sau khi khởi động lại (R11)                                                                                                    | [ ] Dev [ ] QC |

## 10. Ngoài phạm vi

- Gửi cảnh báo (email, Slack) cho người vận hành.
- Bộ nhớ đệm dự phòng hoặc chạy nhiều bản bộ nhớ đệm.
- Mã xác thực email (US-IDENTITY-001, ở nhánh `feature/identity-register`): bộ nhớ đệm là nơi lưu chính, không đọc thẳng dữ liệu gốc; báo M15 theo US đó. Dùng chung trạng thái tạm ngắt của US này.
- Đo số liệu (số lỗi, thời gian phản hồi) lên bảng theo dõi.
- Giới hạn số request theo IP (không dùng bộ nhớ đệm này).
- Hủy bước kiểm quyền khi người dùng đóng trang (D8).

## 11. Cần chốt

<!-- Đã trả lời hết, xem mục 12. -->

| #   | Câu hỏi | Gợi ý trả lời |
| --- | ------- | ------------- |

## 12. Đã chốt

| #   | Câu hỏi                                       | Quyết định                                                                                                                                        | Ngày       |
| --- | --------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- |
| D1  | Bộ nhớ đệm lỗi thì làm gì?                    | Đọc thẳng dữ liệu gốc, người dùng không thấy lỗi. Không ghi song song hai nơi                                                                     | 2026-12-16 |
| D2  | Khi nào tạm ngắt, ngắt bao lâu?               | 5 lỗi liên tiếp, ngắt 30 giây, rồi cho 1 request thử                                                                                              | 2026-12-16 |
| D3  | Chờ bộ nhớ đệm tối đa bao lâu?                | 1 giây mỗi lần hỏi, 2 giây khi nối lần đầu                                                                                                        | 2026-12-16 |
| D4  | Trang kiểm tra sẵn sàng khi bộ nhớ đệm lỗi?   | 200 "Degraded", không chặn bước kiểm sau triển khai                                                                                               | 2026-12-16 |
| D5  | Có ghi nhật ký, có cảnh báo không?            | Ghi nhật ký khi đổi trạng thái và mất hoặc có lại kết nối. Không gửi cảnh báo                                                                     | 2026-12-16 |
| D6  | Cách làm tạm ngắt                             | Tự viết, không dùng thư viện ngoài (theo plan đã duyệt ngày 2026-12-16)                                                                           | 2026-12-16 |
| D7  | Đếm lỗi theo request hay theo lần hỏi?        | Theo lần hỏi, giữ thiết kế. Kiểm quyền hỏi 2 lần nên khi treo mỗi request chậm thêm tối đa khoảng 2 giây và tạm ngắt từ request thứ 3             | 2026-12-16 |
| D8  | Lần thử bị hủy (R6) kiểm thế nào?             | Chỉ bằng test tự động. Không thêm tín hiệu hủy vào bước kiểm quyền: lần thử luôn chạy tới cùng nên vẫn biết bộ nhớ đệm đã ổn chưa                 | 2026-12-16 |
| D9  | "Không có nhật ký mới" ở AC-10 tính dòng nào? | Chỉ các dòng đổi trạng thái M3, M4, M6. M2, M5 lặp theo chu kỳ tự nối lại và dòng ghi nhận mỗi request vốn có không tính. Không thêm chống lặp M2 | 2026-12-16 |
| D10 | Bộ nhớ đệm tắt hẳn thì lần hỏi có chờ không?  | Không. Từ chối ngay, không xếp hàng chờ nối lại                                                                                                   | 2026-12-16 |

## Change Log

| Version | Ngày       | Ai          | Thay đổi                                                                                                                                                                                                                   |
| ------- | ---------- | ----------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| 1       | 2026-12-16 | kelangthang | Tạo mới từ plan đã duyệt                                                                                                                                                                                                   |
| 2       | 2026-12-16 | kelangthang | Sửa theo review vòng 1: đếm lỗi theo lần hỏi, thời gian chờ khoảng 2 giây (R2, R3, AC-01, AC-02, AC-08); R6 chỉ kiểm bằng test tự động; AC-10 chỉ xét M2–M6; tắt hẳn thì từ chối ngay; bỏ số cứng ở mục 4, M3; thêm D7–D10 |
| 3       | 2026-12-16 | kelangthang | Sửa theo review vòng 2: R10, AC-10 chỉ xét M3, M4, M6 (D9); AC-03 chỉ kiểm tự động; AC-04, AC-11 kiểm được qua API; "trang" thành "API"; rút gọn R2, R6                                                                    |
