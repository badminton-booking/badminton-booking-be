using be_rallyhubv2.domain.entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace be_rallyhubv2.infrastructure.persistence.configurations;

public sealed class OwnerRequestDocumentConfiguration : BaseEntityConfiguration<OwnerRequestDocument>
{
    protected override void ConfigureEntity(EntityTypeBuilder<OwnerRequestDocument> builder)
    {
        builder.ToTable("owner_request_documents");

        builder.Property(x => x.StorageKey).IsRequired().HasMaxLength(500);

        // Đếm số ảnh trong đợt 24 giờ. Không lọc is_deleted vì ảnh đã xóa vẫn tính lượt
        builder.HasNamedIndex(x => new { x.UserId, x.QuotaStartedAt }, "ix_owner_request_documents_user_quota");

        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        builder.HasOne(x => x.OwnerRequest).WithMany().HasForeignKey(x => x.OwnerRequestId);
    }
}
