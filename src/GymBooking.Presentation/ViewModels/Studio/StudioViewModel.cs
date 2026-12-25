using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Studio;

/// <summary>
/// Вкладка «Студія» (лекція 7, розділ 7.8): тренери, зали і відомості про застосунок. Поки розклад наповнювали
/// демодані, цієї вкладки не бракувало. Релізна збірка починає з порожньої бази, і без неї
/// власник не мав би де додати першого тренера.
/// </summary>
public sealed partial class StudioViewModel(
    ISender sender,
    INavigator navigator,
    IStudioAccount account,
    IAppVersion app,
    IThemeService theme,
    IDiagnostics diagnostics,
    IDialogService dialogs,
    IErrorReporter errors) : ViewModelBase(dialogs, errors), IPageLifecycle
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTrainers), nameof(SetupHint), nameof(HasSetupHint))]
    public partial IReadOnlyList<TrainerRowViewModel> Trainers { get; set; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasHalls), nameof(SetupHint), nameof(HasSetupHint))]
    public partial IReadOnlyList<HallRowViewModel> Halls { get; set; } = [];

    public bool HasTrainers => Trainers.Count > 0;

    public bool HasHalls => Halls.Count > 0;

    /// <summary>
    /// Що ще потрібно, щоб планувати заняття. Порожньої вкладки замало: людина має знати,
    /// навіщо додавати тренера і зал і чого саме бракує.
    /// </summary>
    public string? SetupHint => (Trainers.Any(t => t.IsActive), HasHalls) switch
    {
        (false, false) => "Щоб планувати заняття, додайте хоча б одного тренера і один зал.",
        (false, true) => "Щоб планувати заняття, додайте хоча б одного тренера, який працює в студії.",
        (true, false) => "Щоб планувати заняття, додайте хоча б один зал.",
        _ => null,
    };

    public bool HasSetupHint => SetupHint is not null;

    public IReadOnlyList<ThemeOption> Themes { get; } = ThemeOption.All;

    /// <summary>Тема змінюється одразу після вибору: кнопка «Зберегти» тут була б зайвим кроком.</summary>
    [ObservableProperty]
    public partial ThemeOption SelectedTheme { get; set; } = ThemeOption.All.First(o => o.Choice == theme.Current);

    partial void OnSelectedThemeChanged(ThemeOption value)
    {
        // Picker на мить передає null, коли сторінку прибирають з екрана.
        if (value is not null)
        {
            theme.Apply(value.Choice);
        }
    }

    public string VersionText { get; } = $"Версія {app.DisplayVersion}, збірка {app.Build}";

    /// <summary>Лише для застосунку із сервером: хто зараз працює.</summary>
    public string? AccountText => account.DisplayName is { } name ? $"Увійшли як {name}" : null;

    [RelayCommand]
    private async Task SignOutAsync()
    {
        if (await Dialogs.ConfirmAsync(
            "Вийти?", "Щоб працювати далі, треба буде ввести пароль.", "Вийти"))
        {
            await account.SignOutAsync();
            await navigator.GoToAsync(Routes.SignIn);
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => LoadAsync(showSpinner: State == PageState.Loading);

    [RelayCommand]
    private Task RetryAsync() => LoadAsync(showSpinner: true);

    [RelayCommand]
    private Task AddTrainerAsync() => navigator.GoToAsync(Routes.NewTrainer);

    [RelayCommand]
    private Task AddHallAsync() => navigator.GoToAsync(Routes.NewHall);

    [RelayCommand]
    private async Task DeactivateTrainerAsync(TrainerRowViewModel? trainer)
    {
        if (trainer is null || !trainer.IsActive)
        {
            return;
        }

        var confirmed = await Dialogs.ConfirmAsync(
            "Тренер більше не працює?",
            $"Нові заняття з тренером {trainer.Name} запланувати вже не вийде. Заплановані раніше заняття лишаться в розкладі.",
            "Так, не працює");
        if (!confirmed)
        {
            return;
        }

        if (await ExecuteAsync(() => sender.SendAsync(new DeactivateTrainer(trainer.Id))))
        {
            await Dialogs.ToastAsync($"{trainer.Name}: більше не працює");
            await LoadAsync(showSpinner: false);
        }
    }

    [RelayCommand]
    private async Task ShareLogAsync()
    {
        try
        {
            if (!await diagnostics.ShareLogAsync())
            {
                await Dialogs.ToastAsync("Журнал порожній: помилок не було");
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Errors.Report(ex, $"{nameof(StudioViewModel)}.ShareLog");
            await Dialogs.AlertAsync("Не вдалося поділитися журналом", UnexpectedErrorMessage);
        }
    }

    protected override Task ReloadAfterConflictAsync() => LoadAsync(showSpinner: false);

    private Task LoadAsync(bool showSpinner) => LoadPageAsync(async () =>
    {
        var result = await sender.QueryAsync<GetStudio, StudioDto>(new GetStudio());
        if (result.IsSuccess)
        {
            Trainers = result.Value.Trainers.Select(t => new TrainerRowViewModel(t)).ToList();
            Halls = result.Value.Halls.Select(h => new HallRowViewModel(h)).ToList();
            State = PageState.Content;
        }

        OnPropertyChanged(nameof(AccountText));
        return result;
    }, showSpinner);
}

/// <summary>Рядок тренера. Стан передано словами, а не лише кольором позначки (лекція 4, розділ 4.20).</summary>
public sealed class TrainerRowViewModel(StudioTrainerDto dto)
{
    public Guid Id { get; } = dto.Id;

    public string Name { get; } = dto.Name;

    public bool IsActive { get; } = dto.IsActive;

    public string StatusText => IsActive ? "Працює" : "Більше не працює";

    public string AccessibleDescription => $"{Name}, {StatusText.ToLowerInvariant()}";
}

/// <summary>Рядок залу.</summary>
public sealed class HallRowViewModel(HallOptionDto dto)
{
    public Guid Id { get; } = dto.Id;

    public string Name { get; } = dto.Name;

    public string CapacityText { get; } = "до " + StudioFormat.Plural(dto.MaxCapacity, "людини", "людей", "людей");

    public string AccessibleDescription => $"{Name}, {CapacityText}";
}
