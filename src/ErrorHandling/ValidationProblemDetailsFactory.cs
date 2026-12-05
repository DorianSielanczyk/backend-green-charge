using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace GreenCharge.API.ErrorHandling;

public static class ValidationProblemDetailsFactory
{
    public const string Code = "VALIDATION_ERROR";

    public static IActionResult Create(ActionContext context)
    {
        var problemDetails = new ValidationProblemDetails(context.ModelState)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Bad Request",
            Detail = "One or more request parameters are invalid.",
            Instance = context.HttpContext.Request.Path,
            Extensions = { ["code"] = Code }
        };

        return new BadRequestObjectResult(problemDetails)
        {
            ContentTypes = { "application/problem+json" }
        };
    }
}
