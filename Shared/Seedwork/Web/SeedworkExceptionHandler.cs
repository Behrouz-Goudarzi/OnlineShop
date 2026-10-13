using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace OnlineShop.Shared.Seedwork.Web;

public sealed class SeedworkExceptionHandler(ILogger<SeedworkExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, message, logLevel) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "منبع موردنظر پیدا نشد.", LogLevel.Information),
            ArgumentException => (StatusCodes.Status400BadRequest, "داده‌های ورودی نامعتبر است.", LogLevel.Information),
            InvalidOperationException => (StatusCodes.Status409Conflict, "عملیات در وضعیت فعلی مجاز نیست.", LogLevel.Information),
            _ => (StatusCodes.Status500InternalServerError, "خطای غیرمنتظره‌ای رخ داده است.", LogLevel.Error)
        };

        logger.Log(logLevel, exception,
            "Catalog request failed. StatusCode: {StatusCode}, ExceptionType: {ExceptionType}",
            statusCode, exception.GetType().Name);

        httpContext.Response.StatusCode = statusCode;
        await Results.Problem(
            statusCode: statusCode,
            title: "خطا در پردازش درخواست",
            detail: message,
            instance: httpContext.Request.Path)
            .ExecuteAsync(httpContext);

        return true;
    }
}
