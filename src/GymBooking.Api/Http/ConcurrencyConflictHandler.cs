using GymBooking.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Diagnostics;

namespace GymBooking.Api.Http;

/// <summary>Двоє змінили той самий агрегат: другий отримує 409 і пояснення, а не 500.</summary>
public sealed class ConcurrencyConflictHandler(IProblemDetailsService problems) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        if (exception is not ConcurrencyConflictException conflict)
        {
            return false;
        }

        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Дані щойно змінив хтось інший",
                Detail = conflict.Message,
                Extensions = { ["code"] = "Conflict" },
            },
        });
    }
}
