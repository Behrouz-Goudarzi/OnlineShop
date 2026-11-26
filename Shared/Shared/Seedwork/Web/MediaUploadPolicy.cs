namespace OnlineShop.Shared.Seedwork.Web;

/// <summary>Pure rules for accepting an uploaded story clip: declared type, size and magic bytes.</summary>
public static class MediaUploadPolicy
{
    public const long MaxBytes = 50 * 1024 * 1024;

    public static readonly IReadOnlyList<string> AllowedContentTypes = ["video/mp4", "video/webm"];

    /// <summary>Returns a Persian rejection message, or <c>null</c> when the type and size are acceptable.</summary>
    public static string? Validate(string? contentType, long length)
    {
        if (string.IsNullOrWhiteSpace(contentType))
            return "نوع فایل مشخص نیست.";
        if (!AllowedContentTypes.Contains(contentType.Trim(), StringComparer.OrdinalIgnoreCase))
            return "فقط ویدئو با فرمت MP4 یا WebM قابل بارگذاری است.";
        if (length <= 0)
            return "فایل انتخاب‌شده خالی است.";
        if (length > MaxBytes)
            return $"حجم ویدئو نباید بیشتر از {MaxBytes / (1024 * 1024)} مگابایت باشد.";
        return null;
    }

    public static string ExtensionFor(string contentType) => contentType.Trim().ToLowerInvariant() switch
    {
        "video/mp4" => ".mp4",
        "video/webm" => ".webm",
        _ => throw new ArgumentOutOfRangeException(nameof(contentType), contentType, "Unsupported media content type.")
    };

    /// <summary>MP4 carries an <c>ftyp</c> box at offset 4; WebM starts with the EBML header.</summary>
    public static bool HasValidSignature(string contentType, ReadOnlySpan<byte> header) => contentType.Trim().ToLowerInvariant() switch
    {
        "video/mp4" => header.Length >= 8
                       && header[4] == (byte)'f' && header[5] == (byte)'t' && header[6] == (byte)'y' && header[7] == (byte)'p',
        "video/webm" => header.Length >= 4
                        && header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
        _ => false
    };
}
