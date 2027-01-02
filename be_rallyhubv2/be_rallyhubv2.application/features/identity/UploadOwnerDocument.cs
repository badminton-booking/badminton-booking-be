using be_rallyhubv2.application.common;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace be_rallyhubv2.application.features.identity;

public sealed record UploadOwnerDocumentCommand(string? Type, Stream? Image)
    : ICommand<UploadOwnerDocumentResponse>, ISensitiveRequest;

public sealed class UploadOwnerDocumentValidator : AbstractValidator<UploadOwnerDocumentCommand>
{
    public UploadOwnerDocumentValidator()
    {
        RuleFor(x => x.Type)
            .Must(type => type is "IDENTITY_FRONT" or "IDENTITY_BACK" or "BUSINESS_LICENSE")
            .WithErrorCode(IdentityErrors.DocumentTypeRequired.Code);

        RuleFor(x => x.Image).Cascade(CascadeMode.Stop)
            .Must(image => image is { Length: > 0 })
            .WithErrorCode(IdentityErrors.DocumentImageRequired.Code)
            .Must(image => image!.Length <= 5_000_000)
            .WithErrorCode(IdentityErrors.DocumentImageTooLarge.Code)
            .Must(image => HasImageHeader(image!))
            .WithErrorCode(IdentityErrors.DocumentImageInvalid.Code);
    }

    private static bool HasImageHeader(Stream image)
    {
        Span<byte> header = stackalloc byte[12];
        image.Position = 0;
        try
        {
            var count = image.ReadAtLeast(header, header.Length, throwOnEndOfStream: false);
            var bytes = header[..count];
            return bytes.StartsWith<byte>([0xFF, 0xD8, 0xFF])
                || bytes.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
                || (count == 12 && bytes.StartsWith("RIFF"u8) && bytes[8..].SequenceEqual("WEBP"u8));
        }
        finally
        {
            // Handler cần đọc lại từ byte đầu để xác định định dạng và tải đủ ảnh.
            image.Position = 0;
        }
    }
}

//handler làm 3 việc:
// + Kiểm còn lượt không (tối đa 20 ảnh mỗi đợt 24 giờ)
// + Tải ảnh lên nơi lưu, chế độ riêng tư
// + Khóa user, đếm lại lượt rồi mới lưu mã ảnh
public sealed class UploadOwnerDocumentHandler(
    ICurrentUser currentUser,
    IUserRepository users,
    IOwnerRequestDocumentRepository documents,
    IFileStorage storage,
    TimeProvider timeProvider,
    ILogger<UploadOwnerDocumentHandler> logger)
    : ICommandHandler<UploadOwnerDocumentCommand, UploadOwnerDocumentResponse>
{
    private const int MaxUploads = 20;
    private static readonly TimeSpan QuotaWindow = TimeSpan.FromHours(24);

    public async Task<Result<UploadOwnerDocumentResponse>> Handle(UploadOwnerDocumentCommand request, CancellationToken cancellationToken)
    {
        // 1. Người đang đăng nhập
        if (currentUser.UserId is not { } userId)
            return Result<UploadOwnerDocumentResponse>.Failure(CommonErrors.Unauthorized);

        // 2. Kiểm lượt lần 1: hết lượt thì dừng luôn, khỏi tải lên Cloudinary
        var quota = await documents.GetLatestQuotaAsync(userId, cancellationToken);
        if (IsFull(quota, timeProvider.GetUtcNow()))
            return Result<UploadOwnerDocumentResponse>.Failure(IdentityErrors.DocumentUploadTooMany);

        // 3. Tải lên khi CHƯA khóa, để không giữ khóa trong lúc chờ. Lỗi thì ném exception => rollback, trả 500
        var storageKey = await storage.UploadPrivateAsync(ToFileUpload(request.Image!), cancellationToken);

        // 4. Khóa user rồi mới đếm lại: máy khác có thể vừa lưu ảnh trong lúc mình tải lên
        await users.LockAsync(userId, cancellationToken);
        var now = timeProvider.GetUtcNow();
        quota = await documents.GetLatestQuotaAsync(userId, cancellationToken);

        // 5. Vừa hết lượt: bỏ ảnh vừa tải lên
        if (IsFull(quota, now))
        {
            await DeleteUploadedAsync(storageKey);
            return Result<UploadOwnerDocumentResponse>.Failure(IdentityErrors.DocumentUploadTooMany);
        }

        // 6. Đợt cũ còn hạn thì tính vào đợt đó, không thì mở đợt mới từ bây giờ
        var document = new OwnerRequestDocument
        {
            UserId = userId,
            Type = ToDocumentType(request.Type),
            StorageKey = storageKey,
            QuotaStartedAt = IsActive(quota, now) ? quota!.StartedAt : now
        };
        documents.Add(document);

        // 7. TransactionBehavior tự lưu và commit, khóa tự mở
        return Result<UploadOwnerDocumentResponse>.Success(new UploadOwnerDocumentResponse(document.Id));
    }

    // Đợt còn trong 24 giờ không. Đúng 24 giờ là hết đợt, đếm lại từ 0
    private static bool IsActive(UploadQuota? quota, DateTimeOffset now)
        => quota is not null && now < quota.StartedAt + QuotaWindow;

    private static bool IsFull(UploadQuota? quota, DateTimeOffset now)
        => IsActive(quota, now) && quota!.Used >= MaxUploads;

    // Xóa lỗi thì chỉ ghi log: khách vẫn phải nhận đúng thông báo hết lượt
    private async Task DeleteUploadedAsync(string storageKey)
    {
        try
        {
            await storage.DeletePrivateAsync(storageKey, CancellationToken.None);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Could not delete unused document {StorageKey}", storageKey);
        }
    }

    // Validator đã kiểm đủ phần đầu tệp, nên ở đây byte đầu tiên là đủ phân biệt 3 định dạng.
    // Không dùng tên tệp và content type client gửi vì client sửa được
    private static FileUpload ToFileUpload(Stream image)
    {
        var firstByte = image.ReadByte();
        image.Position = 0; //quên dòng này thì ảnh tải lên bị thiếu byte đầu

        var (fileName, contentType) = firstByte switch
        {
            0xFF => ("document.jpg", "image/jpeg"),
            0x89 => ("document.png", "image/png"),
            _ => ("document.webp", "image/webp")
        };

        return new FileUpload(image, fileName, contentType, "owner-documents");
    }

    private static OwnerDocumentType ToDocumentType(string? type) => type switch
    {
        "IDENTITY_FRONT" => OwnerDocumentType.IdentityFront,
        "IDENTITY_BACK" => OwnerDocumentType.IdentityBack,
        "BUSINESS_LICENSE" => OwnerDocumentType.BusinessLicense,
        _ => throw new ArgumentOutOfRangeException(nameof(type)) //validator đã chặn trước
    };
}
