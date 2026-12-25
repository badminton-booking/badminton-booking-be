# ADR-009: Một tài khoản có nhiều vai trò, admin dùng tài khoản riêng

- Trạng thái: Đã chốt
- Ngày: 2026-12-14

## Bối cảnh
Chủ sân và nhân viên sân cũng có lúc là khách: đặt sân, đánh giá, lưu cơ sở yêu thích. Cần chốt một tài khoản được giữ một hay nhiều vai trò.

## Quyết định
- Một tài khoản có thể có nhiều vai trò. Quyền của tài khoản là gộp quyền của mọi vai trò.
- Thành chủ sân hoặc nhân viên sân thì **thêm** vai trò, **không gỡ** vai trò khách hàng.
- Tài khoản admin chỉ có vai trò admin. Người làm admin muốn đặt sân thì dùng tài khoản khác.

## Lý do
- Chủ sân không phải tạo tài khoản thứ hai bằng email khác để đi đánh ở sân khác.
- Database đã hỗ trợ sẵn (`user_roles`, `role_permissions`).
- Tách admin để tài khoản quản trị không lẫn với hoạt động của khách.

## Phương án đã loại
- Mỗi tài khoản một vai trò: phải gỡ vai trò khi duyệt chủ sân, thêm chốt chặn, và người dùng phải có nhiều tài khoản.

## Hệ quả
- Kiểm quyền bằng permission (`RequirePermission`), không suy ra từ việc "là khách" hay "là chủ sân".
- Luồng duyệt chủ sân và gán nhân viên chỉ thêm vai trò.
- Chủ sân có tự đặt sân hoặc tự đánh giá cơ sở của mình được không: quyết ở US đặt sân và US đánh giá.
