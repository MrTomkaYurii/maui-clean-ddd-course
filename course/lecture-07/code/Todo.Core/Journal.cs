using Microsoft.Extensions.Logging;

namespace Todo.Core;

/// <summary>Усе, що програма має право записати. Місця для тексту справи тут немає навмисно.</summary>
public static partial class Journal
{
    [LoggerMessage(EventId = 10, Level = LogLevel.Information,
        Message = "Файл оновлено з формату {From} до {To}, справ: {Count}")]
    public static partial void FileUpgraded(ILogger log, int from, int to, int count);

    [LoggerMessage(EventId = 20, Level = LogLevel.Error,
        Message = "Не вдалося зберегти справу {Id}")]
    public static partial void SaveFailed(ILogger log, Exception ex, int id);
}
