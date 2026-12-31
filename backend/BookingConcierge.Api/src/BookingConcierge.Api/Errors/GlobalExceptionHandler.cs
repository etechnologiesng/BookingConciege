using System.ClientModel;
using System.Diagnostics;
using BookingConcierge.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace BookingConcierge.Api.Errors;

public sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        if (context.Response.HasStarted) return false;
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        var (status, code, title, detail, errors) = exception switch
        {
            BookingException booking => (booking.Status, booking.Code,
                StatusTitle(booking.Status), booking.Message, booking.Errors),
            ClientResultException client => (502, "ai_provider_error", "AI provider error",
                "The AI provider request failed. Please try again later.", null),
            OperationCanceledException when !context.RequestAborted.IsCancellationRequested =>
                (504, "request_timeout", "Request timed out", "The request took too long. Please try again.", null),
            BadHttpRequestException badRequest => (badRequest.StatusCode, "invalid_request", "Invalid request",
                "The request could not be read.", null),
            _ => (500, "internal_error", "Internal server error",
                "An unexpected error occurred. Please try again.", null)
        };

        if (status >= 500)
            logger.LogError(exception, "Request failed. Code: {ErrorCode}; TraceId: {TraceId}", code, traceId);
        else
            logger.LogWarning("Request rejected. Code: {ErrorCode}; Status: {Status}; TraceId: {TraceId}", code, status, traceId);

        context.Response.StatusCode = status;
        var extensions = new Dictionary<string, object?>
        {
            ["code"] = code,
            ["traceId"] = traceId
        };
        if (errors is not null) extensions["errors"] = errors;
        await Results.Problem(
            statusCode: status,
            title: title,
            detail: detail,
            instance: context.Request.Path,
            extensions: extensions).ExecuteAsync(context);
        return true;
    }

    private static string StatusTitle(int status) => status switch
    {
        400 => "Invalid request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        409 => "Conflict",
        422 => "Validation failed",
        429 => "Too many requests",
        >= 500 => "Request failed",
        _ => "Request rejected"
    };
}
