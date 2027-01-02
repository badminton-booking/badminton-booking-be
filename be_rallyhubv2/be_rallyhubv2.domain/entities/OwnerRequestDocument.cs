using be_rallyhubv2.domain.enums;

namespace be_rallyhubv2.domain.entities;

public class OwnerRequestDocument : BaseEntity
{
    public Guid UserId { get; set; }
    public OwnerDocumentType Type { get; set; }
    public string StorageKey { get; set; } = null!; // public_id trên Cloudinary, không trả ra API
    public DateTimeOffset QuotaStartedAt { get; set; } // lúc bắt đầu đợt 24 giờ mà ảnh này thuộc về
    public Guid? OwnerRequestId { get; set; } // null = chưa dùng

    // ===== Relationships =====
    public User? User { get; set; }
    public OwnerRequest? OwnerRequest { get; set; }
}
