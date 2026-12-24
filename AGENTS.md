# AGENTS.md — RallyHub Backend

Luật bắt buộc cho mọi AI agent (Codex, Claude Code) làm việc trong repo này.
Luật ở đây thắng mọi thói quen mặc định của bạn. Nếu yêu cầu của người dùng trái với luật này, DỪNG LẠI và hỏi; không tự ý làm.

## Dự án
API đặt sân cầu lông. ASP.NET Core 8, PostgreSQL, Redis, MediatR (CQRS), Carter, EF Core.
Solution: `be_rallyhubv2/be_rallyhubv2.sln`.

## Trước khi viết code
1. Đọc `CONTRIBUTING.md` (quy ước chi tiết). Bắt buộc, kể cả khi task có vẻ nhỏ.
2. Đọc file trong bảng "Khi làm X thì đọc Y" bên dưới nếu task khớp.
3. Tìm code mẫu có sẵn và làm theo đúng kiểu đó. Không phát minh pattern mới.

## Kiến trúc: 4 project, phụ thuộc một chiều
api → application, infrastructure · infrastructure → application · application → domain · domain → không ai

- `domain`: entity, enum, exception, interface repository (`domain/repositories/`). Không package hạ tầng.
- `application`: `common/` (Result, Messages, behaviors, `Ports.cs`, `.resx`), `features/<cụm>/` (use case). Không EF Core, Npgsql, Redis.
- `infrastructure`: `persistence/` (EF, repository, migration, seeder), `services/` (JWT, mail, ảnh, Redis, Google).
- `api`: `Program.cs`, `endpoints/` (Carter), `setup/`.
- Namespace viết thường, đúng thư mục. `api` có RootNamespace `be_rallyhubv2` nên có `be_rallyhubv2.endpoints` và `be_rallyhubv2.setup`.
- Luật tầng được test tự động (`be_rallyhubv2/be_rallyhubv2.tests.unit/architecture/`). Test đỏ thì SỬA CODE, không nới luật.

## Viết một tính năng
- Mẫu chuẩn: `application/features/platform/` + `api/endpoints/PlatformEndpoints.cs`.
- 1 use case = 1 file `<UseCase>.cs`: record `XCommand`/`XQuery` + `XValidator` + `XHandler`.
- Tên type phẳng: `XCommand`, `XQuery`, `XRequest`, `XResponse`. Không lồng trong `static class Command`.
- DTO: `<Cụm>Dtos.cs`. Mã lỗi: `<Cụm>Errors.cs`, tên `<Cụm>.<ĐiềuGì>`.
- Không sửa `Program.cs` hay đăng ký DI: handler, validator, repository, endpoint được quét tự động.

## Luật cứng (vi phạm = PR bị trả)
- Handler KHÔNG gọi `SaveChanges`. Transaction behavior tự lưu khi `Result` thành công.
- Lỗi nghiệp vụ trả `Result.Failure(...)`, KHÔNG ném exception.
- Endpoint chỉ gửi command/query qua `ISender`. KHÔNG dùng repository hay `AppDbContext` trong endpoint.
- Endpoint cần bảo vệ phải có `.RequirePermission(...)` hoặc `.RequireAuthorization()`.
- Đọc dùng `AsNoTracking()`. Phân trang phải có `OrderBy`, dùng `[AsParameters] PageQuery`, trả `PagedResult<T>`.
- Giờ hiện tại trong nghiệp vụ: nhận `TimeProvider`, KHÔNG gọi `DateTime.Now`. Thời điểm là `DateTimeOffset` lưu UTC; đổi giờ Việt Nam bằng `VietnamTime`.
- Tiền là `long` (đồng), validator dùng `.VndAmount()`. Không `decimal`/`double` cho tiền.
- Mã lỗi mới: thêm câu vào CẢ `ErrorMessages.resx` và `ErrorMessages.vi.resx`, và thêm vào `AllCodes()` trong `ErrorMessagesTests`.
- Đặt sân: trong transaction, khóa dòng sân (`FOR NO KEY UPDATE`) trước khi ghi; nhiều sân thì khóa theo thứ tự `Id`.
- KHÔNG nới hay xóa constraint database để "cho chạy được".
- Sửa entity/configuration thì tạo migration trong cùng PR. KHÔNG sửa migration đã merge.
- Database là code first: cột và ràng buộc lấy từ `domain/entities` và `infrastructure/persistence/configurations`, KHÔNG lấy từ tài liệu. Đụng database thì đọc `docs/database/overview.md` trước. Đừng giả định database chặn hộ: không thấy ràng buộc trong configuration hay migration thì handler phải tự kiểm.
- KHÔNG đưa mật khẩu, khóa, connection string thật vào code hay commit.

## Khi làm X thì đọc Y
| Khi làm | Đọc |
|---|---|
| Bất kỳ code nào | `CONTRIBUTING.md` |
| Thêm tính năng mới | `application/features/platform/*`, `application/features/identity/Login.cs` |
| Thêm quyền | `CONTRIBUTING.md` mục Quyền; `domain/PermissionCodes.cs`; `infrastructure/persistence/seeding/ReferenceDataSeeder.cs` |
| Thêm cấu hình nền tảng | `domain/PlatformConfigRules.cs` + `ReferenceDataSeeder.cs` |
| Lỗi sinh từ constraint DB | `application/common/ConstraintViolationBehavior.cs` (`ConstraintErrorMap`) |
| Đặt sân, thanh toán, tiền | `CONTRIBUTING.md` mục 4; `docs/database/overview.md` mục 6 |
| Entity, bảng, cụm nghiệp vụ, từ khóa nghiệp vụ | `be_rallyhubv2/be_rallyhubv2.api/docs/database/overview.md` (và `docs/database/<cụm>.md` nếu có) |
| Câu hỏi "vì sao lại làm thế này" | `be_rallyhubv2/be_rallyhubv2.api/docs/decisions/` |
| Code theo một User Story | TDD đã duyệt trong `be_rallyhubv2/be_rallyhubv2.api/docs/tdd/` |
| Viết hoặc duyệt US / TDD | `be_rallyhubv2/be_rallyhubv2.api/docs/templates/` (bắt đầu từ `README.md`) + `docs/checklists/` |
| Review code, tự kiểm trước PR | `docs/checklists/README.md` + `docs/checklists/review-code.md` |
| Test tính năng, viết file `.http` | `docs/checklists/test-feature.md` |

(Đường dẫn `application/...`, `domain/...`, `infrastructure/...`, `api/...` ở trên nằm trong `be_rallyhubv2/be_rallyhubv2.<tên project>/`.)

## Workflow (bắt buộc)
- "TDD" trong repo này là **tài liệu thiết kế kỹ thuật** (`docs/tdd/`), KHÔNG phải test-driven development.
- US ở `docs/stories/US-<CỤM>-<NNN>-*.md`, TDD ở `docs/tdd/TDD-<CỤM>-<NNN>-*.md` (`docs/` = `be_rallyhubv2/be_rallyhubv2.api/docs/`). Viết theo `docs/templates/`.
- KHÔNG viết code tính năng khi TDD chưa `status: approved`. Thiếu thì dừng và báo người dùng.
- Code theo đúng TDD: đúng API, đúng mã lỗi, đúng file. Test viết theo **mục Test Plan** của TDD; mỗi test gắn `[Trait("Spec", "TDD-<CỤM>-<NNN>/Txx")]`.
- TDD sai hoặc thiếu: dừng, báo người dùng; không tự đổi thiết kế, không tự thêm nghiệp vụ.
- Chỉ leader được đổi `status` sang `approved`.
- Không làm việc ngoài phạm vi task (không tự refactor, không thêm tính năng "tiện tay").
- Khi review hoặc đối chiếu US, TDD với hệ thống: **đúng ý là đạt**, không bắt bẻ câu chữ. Câu thông báo, mã lỗi, tên có sẵn trong hệ thống (vd `Auth.Unauthorized`, `Auth.Forbidden`) mà nghĩa tương đương câu trong US thì dùng lại, không sửa US, không đổi chung. Chỉ báo lỗi khi nghĩa khác hoặc hành vi sai.

## Lệnh
- Build: `dotnet build be_rallyhubv2/be_rallyhubv2.sln -c Release`
- Unit test: `dotnet test be_rallyhubv2/be_rallyhubv2.tests.unit`
- Integration test (cần Docker): `dotnet test be_rallyhubv2/be_rallyhubv2.tests.integration`
- Format: `dotnet format whitespace be_rallyhubv2/be_rallyhubv2.sln`
- Migration: xem `README.md`.

## Git
- Nhánh từ `develop`: `feature/...`, `bugfix/...`, `hotfix/...`. Commit theo Conventional Commits `type(scope): mô tả`.
- Không commit hay push nếu người dùng không yêu cầu. Không dùng `--no-verify`.
- AI không tự chạy `git merge`, `git rebase`, `git reset`, không tạo hay merge PR. Người dùng tự làm.

## File bị cấm
- KHÔNG tạo `AGENTS.override.md` ở bất kỳ đâu. KHÔNG commit `CLAUDE.local.md`.
- Không sửa `AGENTS.md`, `CLAUDE.md`, `CONTRIBUTING.md`, `docs/decisions/` trừ khi người dùng yêu cầu rõ.
