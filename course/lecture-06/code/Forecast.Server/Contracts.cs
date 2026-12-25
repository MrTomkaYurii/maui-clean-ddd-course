namespace Forecast.Server;

// Те, що бачить світ. Змінити назву поля тут означає зламати телефони, яких ми не бачимо.
public sealed record ForecastV1(string City, int Celsius, string Sky, DateTimeOffset MeasuredAt);

public sealed record ReportV1(string City, int Celsius);

public sealed record ReportAccepted(int Number);

public sealed record Login(string Name, string Password);

public sealed record Refresh(string RefreshToken);

public sealed record Tokens(string AccessToken, string RefreshToken, DateTimeOffset ExpiresAt);
