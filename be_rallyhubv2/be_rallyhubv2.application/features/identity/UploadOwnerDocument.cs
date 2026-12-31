using be_rallyhubv2.application.common;
using FluentValidation;

namespace be_rallyhubv2.application.features.identity;

public sealed record UploadOwnerDocumentCommand(string? Type, Stream? Image)
    : ICommand<UploadOwnerDocumentResponse>, ISensitiveRequest;

public sealed class UploadOwnerDocumentValidator : AbstractValidator<UploadOwnerDocumentCommand>
{
    // TODO(Huy): TDD-IDENTITY-003 mục 6.2, phần Validation
}

public sealed class UploadOwnerDocumentHandler
    : ICommandHandler<UploadOwnerDocumentCommand, UploadOwnerDocumentResponse>
{
    // TODO(Tâm): TDD-IDENTITY-003 mục 6.2, phần Xử lý
    public Task<Result<UploadOwnerDocumentResponse>> Handle(UploadOwnerDocumentCommand request, CancellationToken cancellationToken)
        => throw new NotImplementedException();
}
