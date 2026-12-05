using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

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

        var (statusCode, code, detail) = Map(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Request failed with {StatusCode} {Code}", statusCode, code);
        }
        else
        {
            logger.LogInformation("Request failed with {StatusCode} {Code}: {Message}",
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
        await httpContext.Response.WriteAsJsonAsync(
            problemDetails, (JsonSerializerOptions?)null, "application/problem+json", cancellationToken);

        return true;
    }

    private static (int StatusCode, string Code, string Detail) Map(Exception exception) => exception switch
    {
        AppException app =>
            (app.StatusCode, app.Code, app.Message),

        BadHttpRequestException badRequest =>
            (badRequest.StatusCode,
             badRequest.StatusCode == StatusCodes.Status413PayloadTooLarge ? "PAYLOAD_TOO_LARGE" : "BAD_REQUEST",
             "The request could not be read."),

        _ when IsTransientDatabaseError(exception) =>
            (StatusCodes.Status503ServiceUnavailable, "DATABASE_UNAVAILABLE",
             "The service is temporarily unavailable. Please try again later."),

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

    private static bool IsTransientDatabaseError(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is NpgsqlException { IsTransient: true })
            {
                return true;
            }
        }

        return false;
    }
}
