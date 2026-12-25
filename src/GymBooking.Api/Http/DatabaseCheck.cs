using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Scheduling.GetStudio;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GymBooking.Api.Http;

/// <summary>
/// Сервер здоровий, якщо може виконати справжній запит. Процес, який запустився, але не бачить бази,
/// людям нічого не дасть.
/// </summary>
public sealed class DatabaseCheck(IDispatcher dispatcher) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var studio = await dispatcher.QueryAsync<GetStudio, StudioDto>(
            new GetStudio(), cancellationToken);
        return studio.IsSuccess
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy(studio.Error.Message);
    }
}
