using OnlineShop.Shared.Seedwork.Web;
using Xunit;

namespace OnlineShop.Domain.Tests;

public sealed class ImageUploadPolicyTests
{
    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    [InlineData("image/gif")]
    public void Accepts_supported_types_within_the_size_limit(string contentType) =>
        Assert.Null(ImageUploadPolicy.Validate(contentType, 1024));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("image/svg+xml")]
    [InlineData("application/pdf")]
    [InlineData("text/html")]
    public void Rejects_unsupported_or_missing_content_types(string? contentType) =>
        Assert.NotNull(ImageUploadPolicy.Validate(contentType, 1024));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ImageUploadPolicy.MaxBytes + 1)]
    public void Rejects_empty_and_oversized_payloads(long length) =>
        Assert.NotNull(ImageUploadPolicy.Validate("image/png", length));

    [Fact]
    public void Accepts_the_exact_size_limit() =>
        Assert.Null(ImageUploadPolicy.Validate("image/png", ImageUploadPolicy.MaxBytes));

    [Fact]
    public void Maps_each_accepted_type_to_its_own_extension()
    {
        Assert.Equal(".jpg", ImageUploadPolicy.ExtensionFor("image/jpeg"));
        Assert.Equal(".png", ImageUploadPolicy.ExtensionFor("IMAGE/PNG"));
        Assert.Equal(".webp", ImageUploadPolicy.ExtensionFor("image/webp"));
        Assert.Equal(".gif", ImageUploadPolicy.ExtensionFor("image/gif"));
        Assert.Throws<ArgumentOutOfRangeException>(() => ImageUploadPolicy.ExtensionFor("image/svg+xml"));
    }

    [Fact]
    public void Signature_checks_match_the_declared_type()
    {
        Assert.True(ImageUploadPolicy.HasValidSignature("image/jpeg", [0xFF, 0xD8, 0xFF, 0xE0]));
        Assert.True(ImageUploadPolicy.HasValidSignature("image/png", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]));
        Assert.True(ImageUploadPolicy.HasValidSignature("image/gif", "GIF89a"u8));
        Assert.True(ImageUploadPolicy.HasValidSignature("image/webp", "RIFF0000WEBP"u8));
    }

    [Fact]
    public void Signature_checks_reject_a_mismatch_and_a_short_header()
    {
        Assert.False(ImageUploadPolicy.HasValidSignature("image/png", "GIF89a"u8));
        Assert.False(ImageUploadPolicy.HasValidSignature("image/jpeg", [0xFF, 0xD8]));
        Assert.False(ImageUploadPolicy.HasValidSignature("image/webp", "RIFF0000XXXX"u8));
        Assert.False(ImageUploadPolicy.HasValidSignature("image/svg+xml", "<svg"u8));
    }
}
