using System.ComponentModel.DataAnnotations;
using be_rallyhubv2.application.common;
using CloudinaryDotNet.Actions;
using CloudinaryDotNet;
using Microsoft.Extensions.Options;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("be_rallyhubv2.tests.unit")]

namespace be_rallyhubv2.infrastructure.services;

public sealed class CloudinaryFileStorage : IFileStorage
{

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    private static readonly HashSet<string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp" };

    private readonly Cloudinary _cloudinary;
    private readonly CloudinaryOptions _options;

    public CloudinaryFileStorage(IOptions<CloudinaryOptions> options)
    {
        _options = options.Value;
        _cloudinary = new Cloudinary(new Account(_options.CloudName, _options.ApiKey, _options.ApiSecret));
        _cloudinary.Api.Timeout = 30_000;
    }


    public async Task<StoredFile> UploadAsync(FileUpload upload, CancellationToken cancellationToken)
    {
        Validate(upload);

        var result = await _cloudinary.UploadAsync(
            new ImageUploadParams
            {
                File = new FileDescription(upload.FileName, upload.Content),
                Folder = $"{_options.FolderPrefix}/{upload.Folder}"
            },
            cancellationToken);

        if (result.Error is not null)
            throw new InvalidOperationException($"Cloudinary upload failed: {result.Error.Message}");

        return new StoredFile(result.SecureUrl.ToString(), result.PublicId);

    }

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        var result = await _cloudinary.DestroyAsync(new DeletionParams(storageKey));

        if (result.Error is not null)
            throw new InvalidOperationException($"Cloudinary delete failed: {result.Error.Message}");
    }

    public async Task<string> UploadPrivateAsync(FileUpload upload, CancellationToken cancellationToken)
    {
        Validate(upload);
        var result = await _cloudinary.UploadAsync(PrivateUploadParams(upload), cancellationToken);
        if (result.Error is not null || string.IsNullOrWhiteSpace(result.PublicId))
            throw new InvalidOperationException("Cloudinary private upload failed.");

        return result.PublicId;
    }

    public async Task DeletePrivateAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await _cloudinary.DestroyAsync(PrivateDeletionParams(storageKey));
        if (result.Error is not null)
            throw new InvalidOperationException("Cloudinary private delete failed.");
    }

    internal ImageUploadParams PrivateUploadParams(FileUpload upload) => new()
    {
        File = new FileDescription(upload.FileName, upload.Content),
        Folder = $"{_options.FolderPrefix}/{upload.Folder}",
        Type = "authenticated"
    };

    internal static DeletionParams PrivateDeletionParams(string storageKey)
        => new(storageKey) { Type = "authenticated" };

    private void Validate(FileUpload upload)
    {
        if (!AllowedExtensions.Contains(Path.GetExtension(upload.FileName)))
            throw new ArgumentException("Only .jpg, .jpeg, .png and .webp files are allowed.", nameof(upload));

        if (!AllowedContentTypes.Contains(upload.ContentType))
            throw new ArgumentException("Only image/jpeg, image/png and image/webp are allowed.", nameof(upload));

        if (upload.Content.CanSeek && (upload.Content.Length == 0 || upload.Content.Length > _options.MaxFileSizeBytes))
            throw new ArgumentException("The file is empty or larger than the allowed size.", nameof(upload));
    }

}

public sealed class CloudinaryOptions
{
    public const string SectionName = "Cloudinary";

    [Required]
    public string CloudName { get; init; } = string.Empty;

    [Required]
    public string ApiKey { get; init; } = string.Empty;

    [Required]
    public string ApiSecret { get; init; } = string.Empty;

    [Range(1, 100_000_000)]
    public long MaxFileSizeBytes { get; init; } = 5_000_000;

    [Required]
    public string FolderPrefix { get; init; } = "rallyhub";
}
