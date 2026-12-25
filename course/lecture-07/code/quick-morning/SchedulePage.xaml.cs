using System.Globalization;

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
            SELECT Id, Title, StartsAt, Capacity,
                   (SELECT COUNT(*) FROM Bookings WHERE SessionId = Sessions.Id)
            FROM Sessions ORDER BY StartsAt
            """;

        var rows = new List<SessionRow>();
        using var reader = await query.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var capacity = reader.GetInt32(3);
            var free = capacity - reader.GetInt32(4);
            rows.Add(new SessionRow(reader.GetInt64(0), reader.GetString(1),
                $"{reader.GetString(2)}, вільно {free} з {capacity}"));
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

        var hall = connection.CreateCommand();
        hall.CommandText = "SELECT Capacity FROM Sessions WHERE Id = $session";
        hall.Parameters.AddWithValue("$session", sessionId);
        var capacity = Convert.ToInt32(await hall.ExecuteScalarAsync());
        if (booked >= capacity)
        {
            await DisplayAlertAsync("Немає місць", "На це заняття вже записано максимум людей.", "Гаразд");
            return;
        }

        var morning = connection.CreateCommand();
        morning.CommandText = """
            SELECT COUNT(*) FROM Sessions, MorningMembers
            WHERE Id = $session AND Member = $member AND time(StartsAt) >= '12:00:00'
            """;
        morning.Parameters.AddWithValue("$session", sessionId);
        morning.Parameters.AddWithValue("$member", member);
        if (Convert.ToInt32(await morning.ExecuteScalarAsync()) > 0)
        {
            await DisplayAlertAsync("Ранковий абонемент", "Він діє лише на заняття, що починаються до 12:00.", "Гаразд");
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

        var start = connection.CreateCommand();
        start.CommandText = "SELECT StartsAt FROM Sessions WHERE Id = $session";
        start.Parameters.AddWithValue("$session", sessionId);
        var startsAt = DateTime.Parse((string)(await start.ExecuteScalarAsync())!, CultureInfo.InvariantCulture);
        if (startsAt - DateTime.Now < TimeSpan.FromHours(2))
        {
            await DisplayAlertAsync("Запізно", "Скасувати можна не пізніше ніж за дві години до початку.", "Гаразд");
            return;
        }

        var delete = connection.CreateCommand();
        delete.CommandText = "DELETE FROM Bookings WHERE SessionId = $session AND Member = $member";
        delete.Parameters.AddWithValue("$session", sessionId);
        delete.Parameters.AddWithValue("$member", member);
        await delete.ExecuteNonQueryAsync();

        await ShowSessionsAsync();
    }
}
