using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;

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

        var (statusCode, code, detail) = exception switch
        {
            AppException app =>
                (app.StatusCode, app.Code, app.Message),

            HttpRequestException =>
                (StatusCodes.Status502BadGateway, "UPSTREAM_UNAVAILABLE",
                 "Could not reach the Carbon Intensity service. Please try again later."),

            JsonException =>
                (StatusCodes.Status502BadGateway, "UPSTREAM_INVALID_RESPONSE",
                 "The Carbon Intensity service returned data in an unexpected format."),

            _ =>
                (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR",
                 "Something went wrong. Please try again later.")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }
        else
        {
            logger.LogWarning(exception, "Request failed with {StatusCode} {Code}: {Message}",
                statusCode, code, exception.Message);
        }

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = ReasonPhrases.GetReasonPhrase(statusCode),
            Detail = detail,
            Instance = httpContext.Request.Path,
            Extensions = { ["code"] = code }
        };

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
