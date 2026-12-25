using Microsoft.Extensions.Diagnostics.HealthChecks;

/// <summary>Сервер живий, якщо може записати. Відповідь «200» від процесу без диска нічого не варта.</summary>
public sealed class FolderCheck(string folder) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        try
        {
            var probe = Path.Combine(folder, ".probe");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return Task.FromResult(HealthCheckResult.Healthy());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Теку даних не можна змінити.", ex));
        }
    }
}
