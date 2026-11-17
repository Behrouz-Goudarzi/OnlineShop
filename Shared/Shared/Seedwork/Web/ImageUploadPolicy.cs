namespace OnlineShop.Shared.Seedwork.Web;

/// <summary>
/// Pure rules for accepting an uploaded image: declared content type, size and magic-byte signature.
/// It deliberately avoids ASP.NET types so the shared assembly stays usable from a browser host.
/// </summary>
public static class ImageUploadPolicy
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static readonly IReadOnlyList<string> AllowedContentTypes =
        ["image/jpeg", "image/png", "image/webp", "image/gif"];

    /// <summary>Returns a Persian rejection message, or <c>null</c> when the declared type and size are acceptable.</summary>
    public static string? Validate(string? contentType, long length)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return "نوع فایل مشخص نیست.";
        if (!AllowedContentTypes.Contains(contentType.Trim(), StringComparer.OrdinalIgnoreCase))
            return "فقط تصویر با فرمت JPEG، PNG، WebP یا GIF قابل بارگذاری است.";
        if (length <= 0)
            return "فایل انتخاب‌شده خالی است.";
        if (length > MaxBytes)
            return $"حجم تصویر نباید بیشتر از {MaxBytes / (1024 * 1024)} مگابایت باشد.";
        return null;
    }

    /// <summary>Maps an accepted content type to the extension the stored file receives.</summary>
    public static string ExtensionFor(string contentType) => contentType.Trim().ToLowerInvariant() switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        "image/gif" => ".gif",
        _ => throw new ArgumentOutOfRangeException(nameof(contentType), contentType, "Unsupported image content type.")
    };

    /// <summary>Checks the leading bytes of the payload against the signature of the declared type.</summary>
    public static bool HasValidSignature(string contentType, ReadOnlySpan<byte> header) => contentType.Trim().ToLowerInvariant() switch
    {
        "image/jpeg" => StartsWith(header, [0xFF, 0xD8, 0xFF]),
        "image/png" => StartsWith(header, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        "image/gif" => StartsWith(header, "GIF87a"u8) || StartsWith(header, "GIF89a"u8),
        "image/webp" => StartsWith(header, "RIFF"u8) && header.Length >= 12 && StartsWith(header[8..], "WEBP"u8),
        _ => false
    };

    private static bool StartsWith(ReadOnlySpan<byte> header, ReadOnlySpan<byte> signature) =>
        header.Length >= signature.Length && header[..signature.Length].SequenceEqual(signature);
}
