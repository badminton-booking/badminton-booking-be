using be_rallyhubv2.application.features.identity;

namespace be_rallyhubv2.tests.unit.features.identity;

public class UploadOwnerDocumentValidatorTests
{
    private static readonly byte[] Jpg = [0xFF, 0xD8, 0xFF];
    private readonly UploadOwnerDocumentValidator _validator = new();

    private string[] Errors(byte[]? bytes, string? type = "IDENTITY_FRONT")
    {
        using var image = bytes is null ? null : new MemoryStream(bytes);
        var result = _validator.Validate(new UploadOwnerDocumentCommand(type, image));
        if (image is not null) Assert.Equal(0, image.Position);
        return result.Errors.Select(error => error.ErrorCode).ToArray();
    }

    [Theory, Trait("Spec", "TDD-IDENTITY-003/T01")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("DRIVER_LICENSE")]
    [InlineData("0")]
    [InlineData("identity_front")]
    public void Only_exact_document_types_are_allowed(string? type)
        => Assert.Equal("Identity.DocumentTypeRequired", Assert.Single(Errors(Jpg, type)));

    [Theory, Trait("Spec", "TDD-IDENTITY-003/T02")]
    [InlineData("000000186674797068656963")]
    [InlineData("25504446")]
    [InlineData("4D5A")]
    [InlineData("FFD8")]
    [InlineData("524946460000000041564920")]
    public void Unknown_or_incomplete_header_is_rejected(string hex)
        => Assert.Equal("Identity.DocumentImageInvalid", Assert.Single(Errors(Convert.FromHexString(hex))));

    [Theory, Trait("Spec", "TDD-IDENTITY-003/T03")]
    [InlineData("FFD8FF", "IDENTITY_FRONT")]
    [InlineData("89504E470D0A1A0A", "IDENTITY_BACK")]
    [InlineData("524946460400000057454250", "BUSINESS_LICENSE")]
    public void Supported_header_is_accepted_and_stream_rewound(string hex, string type)
        => Assert.Empty(Errors(Convert.FromHexString(hex), type));

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T04")]
    public void Image_is_required_and_limit_is_inclusive()
    {
        Assert.Equal("Identity.DocumentImageRequired", Assert.Single(Errors(null)));
        Assert.Equal("Identity.DocumentImageRequired", Assert.Single(Errors([])));
        var bytes = new byte[5_000_000];
        Jpg.CopyTo(bytes, 0);
        Assert.Empty(Errors(bytes));
        Array.Resize(ref bytes, 5_000_001);
        Assert.Equal("Identity.DocumentImageTooLarge", Assert.Single(Errors(bytes)));
    }

    [Fact, Trait("Spec", "TDD-IDENTITY-003/T05")]
    public void Report_both_fields_but_stop_at_first_image_error()
    {
        Assert.Equal(new[] { "Identity.DocumentTypeRequired", "Identity.DocumentImageRequired" }, Errors(null, null));
        var exe = new byte[6_000_000];
        exe[0] = 0x4D;
        exe[1] = 0x5A;
        Assert.Equal("Identity.DocumentImageTooLarge", Assert.Single(Errors(exe)));
    }
}
