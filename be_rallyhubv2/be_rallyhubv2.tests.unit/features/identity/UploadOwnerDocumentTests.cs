using be_rallyhubv2.application.common;
using be_rallyhubv2.application.features.identity;
using be_rallyhubv2.domain.entities;
using be_rallyhubv2.domain.enums;
using be_rallyhubv2.domain.repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace be_rallyhubv2.tests.unit.features.identity;

public class UploadOwnerDocumentTests
{
    private static readonly DateTimeOffset EightAm = new(2026, 12, 25, 1, 0, 0, TimeSpan.Zero); //8h sáng giờ Việt Nam

    private readonly Guid _userId = Guid.NewGuid();
    private readonly FakeUserRepository _users = new();
    private readonly FakeDocuments _documents;
    private readonly FakeStorage _storage;

    public UploadOwnerDocumentTests()
    {
        _documents = new FakeDocuments(_users);
        _storage = new FakeStorage(_users);
    }

    private sealed record CurrentUser(Guid? UserId) : ICurrentUser
    {
        public bool IsAuthenticated => UserId.HasValue;
    }

    // Trả lần lượt từng kết quả đếm, và nhớ lúc đếm đã khóa user chưa
    private sealed class FakeDocuments(FakeUserRepository users) : IOwnerRequestDocumentRepository
    {
        public Queue<UploadQuota?> Quotas { get; } = new();
        public List<bool> LockedWhenCounting { get; } = [];
        public List<OwnerRequestDocument> Added { get; } = [];

        public Task<UploadQuota?> GetLatestQuotaAsync(Guid userId, CancellationToken cancellationToken)
        {
            LockedWhenCounting.Add(users.Locked.Contains(userId));
            return Task.FromResult(Quotas.Dequeue());
        }

        public void Add(OwnerRequestDocument entity)
        {
            entity.Id = Guid.NewGuid();
            Added.Add(entity);
        }

        public Task<OwnerRequestDocument?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Remove(OwnerRequestDocument entity) => throw new NotSupportedException();
    }

    private sealed class FakeStorage(FakeUserRepository users) : IFileStorage
    {
        public bool FailDelete { get; init; }
        public List<FileUpload> Uploaded { get; } = [];
        public List<string> Deleted { get; } = [];

        public Task<string> UploadPrivateAsync(FileUpload upload, CancellationToken cancellationToken)
        {
            Assert.Empty(users.Locked); //không được giữ khóa trong lúc tải lên
            Assert.Equal(0, upload.Content.Position);
            Uploaded.Add(upload);
            return Task.FromResult("key-1");
        }

        public Task DeletePrivateAsync(string storageKey, CancellationToken cancellationToken)
        {
            Deleted.Add(storageKey);
            return FailDelete ? throw new InvalidOperationException("Cloudinary down") : Task.CompletedTask;
        }

        public Task<StoredFile> UploadAsync(FileUpload upload, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private Task<Result<UploadOwnerDocumentResponse>> UploadAsync(DateTimeOffset now, UploadQuota? before, UploadQuota? afterLock,
        string type = "IDENTITY_FRONT", FakeStorage? storage = null, byte firstByte = 0xFF)
    {
        _users.Locked.Clear(); //mỗi request là 1 transaction riêng, xong là mở khóa
        _documents.Quotas.Clear();
        _documents.Quotas.Enqueue(before);
        _documents.Quotas.Enqueue(afterLock);

        var handler = new UploadOwnerDocumentHandler(new CurrentUser(_userId), _users, _documents, storage ?? _storage,
            new FixedTimeProvider(now), NullLogger<UploadOwnerDocumentHandler>.Instance);
        return handler.Handle(new UploadOwnerDocumentCommand(type, new MemoryStream([firstByte, 1, 2])), default);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T06")]
    public async Task Full_quota_is_rejected_before_uploading()
    {
        var full = new UploadQuota(EightAm, 20);

        var result = await UploadAsync(EightAm.AddHours(7), full, full);

        Assert.Equal("Identity.DocumentUploadTooMany", Assert.Single(result.Errors).Code);
        Assert.Empty(_storage.Uploaded);
        Assert.Empty(_documents.Added);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T07")]
    public async Task Quota_restarts_exactly_24_hours_after_the_first_upload()
    {
        var full = new UploadQuota(EightAm, 20);
        var nextDay = EightAm.AddHours(24);

        var tooEarly = await UploadAsync(nextDay.AddSeconds(-1), full, full);
        var onTime = await UploadAsync(nextDay, full, full);

        Assert.Equal("Identity.DocumentUploadTooMany", Assert.Single(tooEarly.Errors).Code);
        Assert.True(onTime.IsSuccess);
        Assert.Equal(nextDay, Assert.Single(_documents.Added).QuotaStartedAt);
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T08")]
    public async Task First_upload_opens_a_quota_and_later_uploads_join_it()
    {
        var first = await UploadAsync(EightAm, null, null);
        var open = new UploadQuota(EightAm, 5);
        await UploadAsync(EightAm.AddHours(2), open, open, "BUSINESS_LICENSE");

        Assert.All(_documents.Added, x =>
        {
            Assert.Equal(EightAm, x.QuotaStartedAt);
            Assert.Equal(_userId, x.UserId);
            Assert.Equal("key-1", x.StorageKey);
            Assert.Null(x.OwnerRequestId);
        });
        Assert.Equal([OwnerDocumentType.IdentityFront, OwnerDocumentType.BusinessLicense], _documents.Added.Select(x => x.Type));
        Assert.Equal(_documents.Added[0].Id, first.Value.DocumentId);
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-003/T09")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Quota_filled_while_uploading_discards_the_new_image(bool deleteFails)
    {
        var storage = new FakeStorage(_users) { FailDelete = deleteFails };

        var result = await UploadAsync(EightAm.AddHours(1), new UploadQuota(EightAm, 19), new UploadQuota(EightAm, 20), storage: storage);

        Assert.Equal("Identity.DocumentUploadTooMany", Assert.Single(result.Errors).Code);
        Assert.Equal("key-1", Assert.Single(storage.Deleted));
        Assert.Empty(_documents.Added);
        Assert.Equal([false, true], _documents.LockedWhenCounting); //đếm, tải lên, khóa, đếm lại
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-003/T08")]
    [InlineData(0xFF, "document.jpg", "image/jpeg")]
    [InlineData(0x89, "document.png", "image/png")]
    [InlineData((byte)'R', "document.webp", "image/webp")]
    public async Task Stored_file_name_comes_from_the_content(byte firstByte, string fileName, string contentType)
    {
        await UploadAsync(EightAm, null, null, firstByte: firstByte);

        var upload = Assert.Single(_storage.Uploaded);
        Assert.Equal((fileName, contentType, "owner-documents"), (upload.FileName, upload.ContentType, upload.Folder));
    }
}
