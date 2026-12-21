// Найпростіший журнал: рядок у файл із датою. Клас FileLog застосунку росте саме звідси.
var folder = Path.Combine(Path.GetTempPath(), "gymbooking-demo-logs");
Directory.CreateDirectory(folder);

try
{
    BookSession(sessionId: 7);
}
catch (InvalidOperationException ex)
{
    Write("ERR", "Запис на заняття", ex);
}

foreach (var line in File.ReadLines(TodayFile()))
{
    Console.WriteLine(line);
}

string TodayFile() => Path.Combine(folder, $"gymbooking-{DateTime.UtcNow:yyyyMMdd}.log");

void Write(string level, string operation, Exception ex) =>
    File.AppendAllText(TodayFile(), $"{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ss.fffZ} {level} {operation}: {ex.GetType().Name}: {ex.Message}{Environment.NewLine}");

static void BookSession(int sessionId) =>
    throw new InvalidOperationException($"Заняття {sessionId} не має залу.");
