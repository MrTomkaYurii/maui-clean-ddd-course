namespace GymBooking.Screens.Lab.Step5;

/// <summary>Показує кожну відповідь, яка прийшла.</summary>
public sealed class TrustingDayScreen(Func<string, Task<string>> load)
{
    public string SelectedDay { get; private set; } = "";

    public string Shown { get; private set; } = "";

    public async Task SelectAsync(string day)
    {
        SelectedDay = day;
        Shown = await load(day);
    }
}

/// <summary>Показує лише відповідь на останнє запитання.</summary>
public sealed class VersionedDayScreen(Func<string, Task<string>> load)
{
    private int _version;

    public string SelectedDay { get; private set; } = "";

    public string Shown { get; private set; } = "";

    public async Task SelectAsync(string day)
    {
        var version = ++_version;                 // мій номер
        SelectedDay = day;
        var answer = await load(day);
        if (version == _version)                  // чи я досі останній?
        {
            Shown = answer;
        }
    }
}
