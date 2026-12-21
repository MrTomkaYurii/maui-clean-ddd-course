namespace GymBooking.Quick;

public partial class SchedulePage : ContentPage
{
    public SchedulePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ShowSessionsAsync();
    }

    private async Task ShowSessionsAsync()
    {
        using var connection = await QuickDatabase.OpenAsync();
        var query = connection.CreateCommand();
        query.CommandText = """
            SELECT Id, Title, StartsAt,
                   (SELECT COUNT(*) FROM Bookings WHERE SessionId = Sessions.Id)
            FROM Sessions ORDER BY StartsAt
            """;

        var rows = new List<SessionRow>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var free = 20 - reader.GetInt32(3);
            rows.Add(new SessionRow(reader.GetInt64(0), reader.GetString(1),
                $"{reader.GetString(2)}, вільно {free} з 20"));
        }

        SessionsList.ItemsSource = rows;
    }

    private async void OnBookClicked(object? sender, EventArgs e)
    {
        var sessionId = (long)((Button)sender!).CommandParameter;
        var member = await DisplayPromptAsync("Запис", "Прізвище клієнта");
        if (string.IsNullOrWhiteSpace(member))
        {
            return;
        }

        using var connection = await QuickDatabase.OpenAsync();

        var count = connection.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Bookings WHERE SessionId = $session";
        count.Parameters.AddWithValue("$session", sessionId);
        var booked = Convert.ToInt32(await count.ExecuteScalarAsync());
        if (booked >= 20)
        {
            await DisplayAlertAsync("Немає місць", "На це заняття вже записано максимум людей.", "Гаразд");
            return;
        }

        var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO Bookings (SessionId, Member) VALUES ($session, $member)";
        insert.Parameters.AddWithValue("$session", sessionId);
        insert.Parameters.AddWithValue("$member", member);
        await insert.ExecuteNonQueryAsync();

        await ShowSessionsAsync();
    }

    private async void OnCancelClicked(object? sender, EventArgs e)
    {
        var sessionId = (long)((Button)sender!).CommandParameter;
        var member = await DisplayPromptAsync("Скасування", "Прізвище клієнта");
        if (string.IsNullOrWhiteSpace(member))
        {
            return;
        }

        using var connection = await QuickDatabase.OpenAsync();

        var delete = connection.CreateCommand();
        delete.CommandText = "DELETE FROM Bookings WHERE SessionId = $session AND Member = $member";
        delete.Parameters.AddWithValue("$session", sessionId);
        delete.Parameters.AddWithValue("$member", member);
        await delete.ExecuteNonQueryAsync();

        await ShowSessionsAsync();
    }
}
