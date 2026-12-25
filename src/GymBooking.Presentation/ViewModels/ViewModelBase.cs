using CommunityToolkit.Mvvm.ComponentModel;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels;

/// <summary>
/// Стан екрана, що завантажує дані. Чотири стани взаємовиключні, і для кожного сторінка має
/// власне представлення: індикатор, вміст, порожній стан з підказкою, помилку з кнопкою повтору.
/// </summary>
public enum PageState
{
    Loading,
    Content,
    Empty,
    Error,
}

/// <summary>
/// Базовий клас для всіх ViewModels. ObservableObject з CommunityToolkit.Mvvm реалізує
/// INotifyPropertyChanged, а атрибут [ObservableProperty] генерує властивості.
/// Тут же зосереджено поведінку, однакову для всіх екранів: стан сторінки, блокування
/// повторних натискань і перетворення збоїв на зрозумілі людині повідомлення.
/// </summary>
public abstract partial class ViewModelBase(IDialogService dialogs, IErrorReporter errors) : ObservableObject
{
    public const string UnexpectedErrorMessage =
        "Дію не виконано через технічну помилку. Спробуйте ще раз; якщо помилка повториться, перезапустіть застосунок.";

    protected IDialogService Dialogs { get; } = dialogs;

    protected IErrorReporter Errors { get; } = errors;

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    public bool IsNotBusy => !IsBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLoading), nameof(IsContent), nameof(IsEmpty), nameof(IsError))]
    public partial PageState State { get; set; } = PageState.Loading;

    /// <summary>Текст для стану <see cref="PageState.Error"/>: що сталося і що можна зробити.</summary>
    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool IsLoading => State == PageState.Loading;

    public bool IsContent => State == PageState.Content;

    public bool IsEmpty => State == PageState.Empty;

    public bool IsError => State == PageState.Error;

    /// <summary>
    /// Завантаження даних екрана. Бізнес-помилка і виняток ведуть у стан помилки з повідомленням,
    /// а не в діалог: людина бачить, що екран не завантажився, і може натиснути «Спробувати ще раз».
    /// </summary>
    protected async Task LoadPageAsync(Func<Task<Result>> load, bool showSpinner = true)
    {
        ArgumentNullException.ThrowIfNull(load);
        if (showSpinner)
        {
            State = PageState.Loading;
        }

        try
        {
            var result = await load();
            if (result.IsFailure)
            {
                ErrorMessage = result.Error.Message;
                State = PageState.Error;
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Errors.Report(ex, $"{GetType().Name}.Load");
            ErrorMessage = "Не вдалося завантажити дані. Перевірте, чи є вільне місце на пристрої, і спробуйте ще раз.";
            State = PageState.Error;
        }
    }

    /// <summary>
    /// Дія користувача, що змінює дані. Поки вона триває, повторне натискання ігнорується.
    /// Конфлікт конкурентності (лекція 2, розділ 2.15) пояснюється людині і веде до перечитування екрана.
    /// </summary>
    /// <param name="onFailure">Як показати бізнес-помилку; без нього вона з'являється в діалозі.</param>
    /// <returns><c>true</c>, якщо дія вдалася.</returns>
    protected async Task<bool> ExecuteAsync(Func<Task<Result>> action, Func<Error, Task>? onFailure = null)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsBusy)
        {
            return false;
        }

        IsBusy = true;
        try
        {
            var result = await action();
            if (result.IsSuccess)
            {
                return true;
            }

            await (onFailure?.Invoke(result.Error) ?? Dialogs.AlertAsync("Не вдалося", result.Error.Message));
            return false;
        }
        catch (ConcurrencyConflictException ex)
        {
            await Dialogs.AlertAsync("Дані щойно змінилися", ex.Message);
            await ReloadAfterConflictAsync();
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Errors.Report(ex, $"{GetType().Name}.Execute");
            await Dialogs.AlertAsync("Щось пішло не так", UnexpectedErrorMessage);
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Що робити після конфлікту: зазвичай перечитати дані екрана.</summary>
    protected virtual Task ReloadAfterConflictAsync() => Task.CompletedTask;
}
