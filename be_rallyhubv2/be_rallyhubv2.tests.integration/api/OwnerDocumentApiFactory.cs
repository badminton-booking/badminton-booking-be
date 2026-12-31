using System.Collections.Concurrent;
using be_rallyhubv2.application.common;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace be_rallyhubv2.tests.integration.api;

// Thay Cloudinary: nhớ ảnh đã tải và đã xóa, báo lỗi được, dừng chờ được
public sealed class FakeFileStorage : IFileStorage
{
    public bool Fail { get; set; }
    public Func<Task>? OnUploaded { get; set; } //chạy sau khi ảnh đã lên, trước khi trả về cho handler
    public ConcurrentQueue<string> Uploaded { get; } = new();
    public ConcurrentQueue<string> Deleted { get; } = new();

    public async Task<string> UploadPrivateAsync(FileUpload upload, CancellationToken cancellationToken)
    {
        if (Fail) throw new InvalidOperationException("Storage down");

        var key = $"{upload.Folder}/{Guid.NewGuid():N}";
        Uploaded.Enqueue(key);
        if (OnUploaded is { } wait) await wait();
        return key;
    }

    public Task DeletePrivateAsync(string storageKey, CancellationToken cancellationToken)
    {
        Deleted.Enqueue(storageKey);
        return Task.CompletedTask;
    }

    public Task<StoredFile> UploadAsync(FileUpload upload, CancellationToken cancellationToken) => throw new NotSupportedException();
    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken) => throw new NotSupportedException();
}

public sealed class OwnerDocumentApiFactory : AuthApiFactory
{
    public FakeFileStorage Storage { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<IFileStorage>(Storage));
    }
}
