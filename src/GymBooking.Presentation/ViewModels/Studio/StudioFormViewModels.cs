using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Studio;

/// <summary>Новий тренер: одне поле, помилка домену біля нього.</summary>
public sealed partial class NewTrainerViewModel : ViewModelBase
{
    private readonly ISender _sender;
    private readonly INavigator _navigator;

    public NewTrainerViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Новий тренер";
        State = PageState.Content;
    }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NameError { get; set; }

    partial void OnNameChanged(string value) => NameError = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        NameError = null;
        var saved = await ExecuteAsync(
            async () => await _sender.SendAsync<AddTrainer, TrainerId>(new AddTrainer(Name)),
            error =>
            {
                // У формі одне поле, тож будь-яка бізнес-помилка стосується саме його.
                NameError = error.Message;
                return Task.CompletedTask;
            });
        if (saved)
        {
            await Dialogs.ToastAsync($"Тренера {Name.Trim()} додано");
            await _navigator.GoBackAsync();
        }
    }
}

/// <summary>Новий зал: назва і найбільша кількість людей (BR-14).</summary>
public sealed partial class NewHallViewModel : ViewModelBase
{
    public const int DefaultCapacity = 15;

    private readonly ISender _sender;
    private readonly INavigator _navigator;

    public NewHallViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Новий зал";
        State = PageState.Content;
    }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NameError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CapacityText))]
    public partial int Capacity { get; set; } = DefaultCapacity;

    [ObservableProperty]
    public partial string? CapacityError { get; set; }

    public string CapacityText => "до " + Formatting.StudioFormat.Plural(Capacity, "людини", "людей", "людей");

    public int MinCapacity => Domain.Scheduling.Capacity.Min;

    public int MaxCapacity => Domain.Scheduling.Capacity.Max;

    partial void OnNameChanged(string value) => NameError = null;

    partial void OnCapacityChanged(int value) => CapacityError = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        NameError = CapacityError = null;
        var saved = await ExecuteAsync(
            async () => await _sender.SendAsync<AddHall, HallId>(new AddHall(Name, Capacity)),
            ShowErrorAsync);
        if (saved)
        {
            await Dialogs.ToastAsync($"Зал «{Name.Trim()}» додано");
            await _navigator.GoBackAsync();
        }
    }

    private Task ShowErrorAsync(Error error)
    {
        // Місткість має власний код правила; усе інше (порожня назва, назва вже зайнята) — про назву.
        if (error.Code == "BR-14")
        {
            CapacityError = error.Message;
        }
        else
        {
            NameError = error.Message;
        }

        return Task.CompletedTask;
    }
}
