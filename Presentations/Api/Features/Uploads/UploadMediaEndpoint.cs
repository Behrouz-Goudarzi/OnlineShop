using OnlineShop.Shared.Seedwork.Web;
using Microsoft.AspNetCore.RateLimiting;

namespace OnlineShop.Api.Features.Uploads;

/// <summary>Stores an admin-uploaded story clip or background track under <c>wwwroot/Uploads</c> and returns its absolute URL.</summary>
internal static class UploadMediaEndpoint
{
    private const string FolderName = "Uploads";
    private const int SignatureLength = 16;

    internal static IEndpointRouteBuilder MapUploadMediaEndpoint(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/admin/uploads/media", HandleAsync)
            .RequireAuthorization("BackOffice")
            .RequireRateLimiting("uploads")
            .DisableAntiforgery()
            .WithName("UploadMedia");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(IFormFile? file, HttpRequest request, IWebHostEnvironment environment,
        ILoggerFactory loggerFactory, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            return Reject("فایلی برای بارگذاری انتخاب نشده است.");

        var error = MediaUploadPolicy.Validate(file.ContentType, file.Length);
        if (error is not null)
            return Reject(error);

        var header = new byte[SignatureLength];
        int read;
        await using (var head = file.OpenReadStream())
        {
            read = await head.ReadAtLeastAsync(header, SignatureLength, throwOnEndOfStream: false, ct);
        }

        if (!MediaUploadPolicy.HasValidSignature(file.ContentType, header.AsSpan(0, read)))
            return Reject("محتوای فایل با فرمت اعلام‌شده هم‌خوانی ندارد.");

        var fileName = $"{Guid.NewGuid():N}{MediaUploadPolicy.ExtensionFor(file.ContentType)}";
        var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), FolderName);
        Directory.CreateDirectory(folder);

        await using (var source = file.OpenReadStream())
        await using (var target = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew, FileAccess.Write,
                         FileShare.None, 81920, useAsync: true))
        {
            await source.CopyToAsync(target, ct);
        }

        loggerFactory.CreateLogger(typeof(UploadMediaEndpoint)).LogInformation(
            "Stored uploaded media {FileName} ({Bytes} bytes).", fileName, file.Length);

        var url = $"{request.Scheme}://{request.Host}{request.PathBase}/{FolderName}/{fileName}";
        return Results.Ok(new UploadImageResponse(url, fileName, file.Length));
    }

    private static IResult Reject(string detail) =>
        Results.Problem(detail: detail, title: "بارگذاری رسانه نامعتبر است", statusCode: StatusCodes.Status400BadRequest);
}
