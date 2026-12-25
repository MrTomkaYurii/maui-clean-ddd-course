using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Common;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Forms;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Schedule;

/// <summary>Варіант тривалості для вибору: 45 хв, 1 год, 1,5 год, 2 год.</summary>
public sealed record DurationOption(TimeSpan Value, string Label);

/// <summary>
/// Форма «Нове заняття» (UC-01). Бізнес-правила (назва, місткість, накладки BR-06) перевіряє
/// сценарій; форма лише показує його помилки біля відповідних полів. Сама форма перевіряє тільки
/// те, чого сценарій знати не може: чи обрано значення у списку і чи існує введений час у поясі студії.
/// </summary>
public sealed partial class NewSessionViewModel : ViewModelBase, IPageLifecycle
{
    public const int DefaultCapacity = 12;

    private static readonly FieldErrors ErrorFields = new(new Dictionary<string, string>
    {
        ["Scheduling.Title"] = nameof(SessionTitle),
        ["Scheduling.TrainerInactive"] = nameof(SelectedTrainer),
        ["Scheduling.StartInPast"] = nameof(Date),
        ["Scheduling.Duration"] = nameof(SelectedDuration),
        ["BR-14"] = nameof(Capacity),
    });

    private readonly ISender _sender;
    private readonly INavigator _navigator;
    private readonly TimeProvider _time;

    public NewSessionViewModel(
        ISender sender, INavigator navigator, TimeProvider time, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        _time = time;
        Title = "Нове заняття";
        MinimumDate = time.Today().ToDateTime(TimeOnly.MinValue);
        Date = MinimumDate.AddDays(1);
        Time = new TimeSpan(18, 0, 0);
        SelectedDuration = Durations[1];
    }

    public IReadOnlyList<DurationOption> Durations { get; } =
    [
        new(TimeSpan.FromMinutes(45), "45 хв"),
        new(TimeSpan.FromHours(1), "1 год"),
        new(TimeSpan.FromMinutes(90), "1,5 год"),
        new(TimeSpan.FromHours(2), "2 год"),
    ];

    [ObservableProperty]
    public partial IReadOnlyList<TrainerOptionDto> Trainers { get; set; } = [];

    [ObservableProperty]
    public partial IReadOnlyList<HallOptionDto> Halls { get; set; } = [];

    [ObservableProperty]
    public partial string SessionTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? SessionTitleError { get; set; }

    [ObservableProperty]
    public partial TrainerOptionDto? SelectedTrainer { get; set; }

    [ObservableProperty]
    public partial string? SelectedTrainerError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CapacityHint), nameof(MaxCapacity))]
    public partial HallOptionDto? SelectedHall { get; set; }

    [ObservableProperty]
    public partial string? SelectedHallError { get; set; }

    public DateTime MinimumDate { get; }

    [ObservableProperty]
    public partial DateTime Date { get; set; }

    [ObservableProperty]
    public partial TimeSpan Time { get; set; }

    [ObservableProperty]
    public partial string? DateError { get; set; }

    [ObservableProperty]
    public partial DurationOption SelectedDuration { get; set; }

    [ObservableProperty]
    public partial string? SelectedDurationError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CapacityText))]
    public partial int Capacity { get; set; } = DefaultCapacity;

    /// <summary>«12 місць», «3 місця», «1 місце».</summary>
    public string CapacityText => StudioFormat.Plural(Capacity, "місце", "місця", "місць");

    [ObservableProperty]
    public partial string? CapacityError { get; set; }

    /// <summary>Помилка, яку не можна прив'язати до одного поля, наприклад накладка BR-06.</summary>
    [ObservableProperty]
    public partial string? FormError { get; set; }

    public int MaxCapacity => SelectedHall?.MaxCapacity ?? DefaultCapacity;

    public string CapacityHint => SelectedHall is null
        ? "Оберіть зал, щоб побачити, скільки людей він вміщує."
        : $"У залі «{SelectedHall.Name}» до {StudioFormat.Plural(SelectedHall.MaxCapacity, "місця", "місць", "місць")}.";

    partial void OnSelectedHallChanged(HallOptionDto? value)
    {
        if (value is not null && Capacity > value.MaxCapacity)
        {
            Capacity = value.MaxCapacity;
        }
    }

    [RelayCommand]
    private Task AppearingAsync() => Trainers.Count > 0 ? Task.CompletedTask : LoadAsync();

    [RelayCommand]
    private Task RetryAsync() => LoadAsync();

    /// <summary>
    /// Вихід із порожнього стану. Без нього форма в релізній збірці була глухим кутом:
    /// вона просила тренера і зал, але не казала, де їх додати (лекція 7, розділ 7.8).
    /// </summary>
    [RelayCommand]
    private Task OpenStudioAsync() => _navigator.GoToAsync(Routes.Studio);

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearErrors();
        if (SelectedTrainer is null)
        {
            SelectedTrainerError = "Оберіть тренера.";
        }

        if (SelectedHall is null)
        {
            SelectedHallError = "Оберіть зал.";
        }

        var start = StartInStudioTime();
        if (start is null)
        {
            DateError = $"О {Time:hh\\:mm} цього дня годинник переводять уперед, і такого часу не існує. Оберіть інший час.";
        }

        if (SelectedTrainer is null || SelectedHall is null || start is null)
        {
            return;
        }

        var command = new ScheduleSession(
            SessionTitle, SelectedTrainer.Id, SelectedHall.Id, start.Value, SelectedDuration.Value, Capacity);
        if (await ExecuteAsync(() => SendAsync(command), ShowErrorAsync))
        {
            await Dialogs.ToastAsync("Заняття заплановано");
            await _navigator.GoBackAsync();
        }
    }

    /// <summary>
    /// Дата і час з форми — це місцевий час студії. Навесні одна година доби не існує
    /// (03:00–03:59 в останню неділю березня), і перетворювати такий час «якось» не можна.
    /// </summary>
    private DateTimeOffset? StartInStudioTime()
    {
        var local = DateTime.SpecifyKind(Date.Date + Time, DateTimeKind.Unspecified);
        var zone = _time.LocalTimeZone;
        return zone.IsInvalidTime(local) ? null : new DateTimeOffset(local, zone.GetUtcOffset(local));
    }

    private async Task<Result> SendAsync(ScheduleSession command) =>
        await _sender.SendAsync<ScheduleSession, Domain.Scheduling.ClassSessionId>(command);

    private Task ShowErrorAsync(Error error)
    {
        switch (ErrorFields.FieldFor(error))
        {
            case nameof(SessionTitle): SessionTitleError = error.Message; break;
            case nameof(SelectedTrainer): SelectedTrainerError = error.Message; break;
            case nameof(Date): DateError = error.Message; break;
            case nameof(SelectedDuration): SelectedDurationError = error.Message; break;
            case nameof(Capacity): CapacityError = error.Message; break;
            default: FormError = error.Message; break;
        }

        return Task.CompletedTask;
    }

    private void ClearErrors()
    {
        SessionTitleError = SelectedTrainerError = SelectedHallError = DateError = SelectedDurationError = CapacityError = FormError = null;
    }

    private Task LoadAsync() => LoadPageAsync(async () =>
    {
        var result = await _sender.QueryAsync<GetStudioResources, StudioResourcesDto>(new GetStudioResources());
        if (result.IsSuccess)
        {
            Trainers = result.Value.Trainers;
            Halls = result.Value.Halls;
            State = Trainers.Count == 0 || Halls.Count == 0 ? PageState.Empty : PageState.Content;
        }

        return result;
    });
}
