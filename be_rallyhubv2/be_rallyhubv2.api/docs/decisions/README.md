# Quyết định của team (ADR)

Mỗi quyết định thiết kế đã chốt là **một file riêng** `ADR-xxx-ten-ngan.md`, ghi rõ: bối cảnh, quyết định, lý do, phương án đã loại.
AI và người đọc file này để biết **vì sao** làm thế, và không đề xuất lại phương án đã bị loại.

| Số | Quyết định | Trạng thái |
|---|---|---|
| [001](ADR-001-bon-project.md) | Gộp còn 4 project, phụ thuộc một chiều | Đã chốt |
| [002](ADR-002-mediatr-pipeline.md) | MediatR + pipeline behavior, handler không gọi `SaveChanges` | Đã chốt |
| [003](ADR-003-mot-use-case-mot-file.md) | 1 use case = 1 file, tên type phẳng | Đã chốt |
| [004](ADR-004-tien-la-long.md) | Tiền là `long` (đồng) | Đã chốt |
| [005](ADR-005-thoi-diem-utc.md) | Thời điểm là `DateTimeOffset` UTC, giờ qua `TimeProvider` | Đã chốt |
| [006](ADR-006-cookie-httponly.md) | Token trong cookie HttpOnly, chống CSRF bằng kiểm origin | Đã chốt |
| [007](ADR-007-khoa-san-theo-thu-tu.md) | Đặt sân khóa dòng sân theo thứ tự `Id` | Đã chốt |
| [008](ADR-008-result-va-loi-song-ngu.md) | Lỗi nghiệp vụ là `Result`, thông báo song ngữ bằng `.resx` | Đã chốt |
| [009](ADR-009-tai-khoan-nhieu-vai-tro.md) | Một tài khoản có nhiều vai trò, admin dùng tài khoản riêng | Đã chốt |

## Quy tắc

- Trạng thái: `Đề xuất` → `Đã chốt` → `Thay thế bởi ADR-xxx`.
- ADR đã chốt **không sửa nội dung**. Muốn đổi thì viết ADR mới, rồi ghi "Thay thế bởi ADR-xxx" vào ADR cũ.
- Chốt quyết định mới thì viết ADR **trong cùng PR** với code thực hiện nó.
- Chỉ leader duyệt (xem `.github/CODEOWNERS`).

## Mẫu

```markdown
# ADR-xxx: <quyết định, một câu>

- Trạng thái: Đã chốt
- Ngày: yyyy-mm-dd

## Bối cảnh
<vấn đề gì buộc phải chọn>

## Quyết định
<chọn gì>

## Lý do
- ...

## Phương án đã loại
- <phương án>: <vì sao loại>

## Hệ quả
- ...
```
