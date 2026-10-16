using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace OnlineShop.Api.Infrastructure.Exceptions;

internal sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (statusCode, detail, logLevel) = exception switch
        {
            KeyNotFoundException => (StatusCodes.Status404NotFound, "منبع موردنظر پیدا نشد.", LogLevel.Information),
            ArgumentException => (StatusCodes.Status400BadRequest, "داده‌های ورودی نامعتبر است.", LogLevel.Information),
            InvalidOperationException => (StatusCodes.Status409Conflict, "عملیات در وضعیت فعلی مجاز نیست.", LogLevel.Information),
            _ => (StatusCodes.Status500InternalServerError, "خطای غیرمنتظره‌ای رخ داده است.", LogLevel.Error)
        };

        logger.Log(logLevel, exception, "Request failed with {StatusCode}", statusCode);
        httpContext.Response.StatusCode = statusCode;
        await Results.Problem(
            statusCode: statusCode,
            title: "خطا در پردازش درخواست",
            detail: detail,
            instance: httpContext.Request.Path)
            .ExecuteAsync(httpContext);

        return true;
    }
}
