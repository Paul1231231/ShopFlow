using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Ordering.Domain.Exceptions;

namespace Ordering.API.Infrastructure;

public sealed class OrderingExceptionHandler(ILogger<OrderingExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            OrderingDomainException ex => (StatusCodes.Status400BadRequest, "Domain Rule Violation", ex.Message),
            ValidationException ex => (StatusCodes.Status400BadRequest, "Validation Failed",
                string.Join("; ", ex.Errors.Select(e => e.ErrorMessage))),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error", "An unexpected error occurred.")
        };

        if (status == 500)
            logger.LogError(exception, "Unhandled exception in Ordering.API");

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        }, ct);

        return true;
    }
}
