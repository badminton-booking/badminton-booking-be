using be_rallyhubv2.application.common;
using FluentValidation;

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

public sealed class UploadOwnerDocumentHandler
    : ICommandHandler<UploadOwnerDocumentCommand, UploadOwnerDocumentResponse>
{
    // TODO(Tâm): TDD-IDENTITY-003 mục 6.2, phần Xử lý
    public Task<Result<UploadOwnerDocumentResponse>> Handle(UploadOwnerDocumentCommand request, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
