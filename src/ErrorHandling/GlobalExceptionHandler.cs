using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace GreenCharge.API.ErrorHandling;

public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {

        if (httpContext.RequestAborted.IsCancellationRequested)
        {
            logger.LogDebug("Request was cancelled by the client.");
            return true;
        }

        var (statusCode, code, title, detail) = exception switch
        {
            AppException app =>
                (app.StatusCode, app.Code, "Request failed", app.Message),

            HttpRequestException or TimeoutException =>
                (StatusCodes.Status502BadGateway, "UPSTREAM_UNAVAILABLE", "Upstream service unavailable",
                 "Could not reach the Carbon Intensity service. Please try again later."),

            JsonException =>
                (StatusCodes.Status502BadGateway, "UPSTREAM_INVALID_RESPONSE", "Invalid upstream response",
                 "The Carbon Intensity service returned data in an unexpected format."),

            _ =>
                (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR", "Unexpected error",
                 "Something went wrong. Please try again later.")
        };

        if (statusCode >= 500 && exception is not HttpRequestException and not JsonException)
        {
            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }
        else
        {
            logger.LogWarning(exception, "Request failed with {StatusCode}: {Message}",
                statusCode, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions = { ["code"] = code }
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
