using OnlineShop.Shared.Seedwork.Web;
using Microsoft.AspNetCore.RateLimiting;

namespace OnlineShop.Api.Features.Uploads;

/// <summary>Stores an admin-uploaded image under <c>wwwroot/Uploads</c> and returns its absolute URL.</summary>
internal static class UploadImageEndpoint
{
    private const string FolderName = "Uploads";
    private const int SignatureLength = 12;

    internal static IEndpointRouteBuilder MapUploadImageEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/uploads/images", HandleAsync)
            .RequireAuthorization("BackOffice")
            .RequireRateLimiting("uploads")
            .DisableAntiforgery()
            .WithName("UploadImage");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(IFormFile? file, HttpRequest request, IWebHostEnvironment environment,
        ILoggerFactory loggerFactory, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return Reject("فایلی برای بارگذاری انتخاب نشده است.");

        var error = ImageUploadPolicy.Validate(file.ContentType, file.Length);
        if (error is not null)
            return Reject(error);

        var header = new byte[SignatureLength];
        int read;
        await using (var head = file.OpenReadStream())
        {
            read = await head.ReadAtLeastAsync(header, SignatureLength, throwOnEndOfStream: false, ct);
        }

        if (!ImageUploadPolicy.HasValidSignature(file.ContentType, header.AsSpan(0, read)))
            return Reject("محتوای فایل با فرمت تصویر اعلام‌شده هم‌خوانی ندارد.");

        var fileName = $"{Guid.NewGuid():N}{ImageUploadPolicy.ExtensionFor(file.ContentType)}";
        var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), FolderName);
        Directory.CreateDirectory(folder);

        await using (var source = file.OpenReadStream())
        await using (var target = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, 81920, useAsync: true))
        {
            await source.CopyToAsync(target, ct);
        }

        loggerFactory.CreateLogger(typeof(UploadImageEndpoint)).LogInformation(
            "Stored uploaded image {FileName} ({Bytes} bytes).", fileName, file.Length);

        var url = $"{request.Scheme}://{request.Host}{request.PathBase}/{FolderName}/{fileName}";
        return Results.Ok(new UploadImageResponse(url, fileName, file.Length));
    }

    private static IResult Reject(string detail) =>
        Results.Problem(detail: detail, title: "بارگذاری تصویر نامعتبر است", statusCode: StatusCodes.Status400BadRequest);
}

internal sealed record UploadImageResponse(string Url, string FileName, long Size);
