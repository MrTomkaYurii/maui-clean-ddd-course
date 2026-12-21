using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>
/// Пошук клієнтів під час набору. Запит іде не на кожну літеру, а після паузи <see cref="SearchDelay"/>:
/// людина, що друкує «Шевчук», не мусить чекати шести запитів. Кожна нова літера збільшує номер пошуку,
/// і пошук, номер якого вже застарів, після паузи просто нічого не робить.
/// </summary>
public abstract partial class MemberSearchViewModel(ISender sender, IDialogService dialogs, IErrorReporter errors)
    : ViewModelBase(dialogs, errors), IPageLifecycle
{
    private int _searchVersion;

    protected ISender Sender { get; } = sender;

    /// <summary>Пауза після останньої літери. Тести ставлять нуль.</summary>
    public TimeSpan SearchDelay { get; set; } = TimeSpan.FromMilliseconds(300);

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial IReadOnlyList<MemberRowViewModel> Members { get; set; } = [];

    public string EmptyMessage => string.IsNullOrWhiteSpace(SearchText)
        ? "Клієнтів ще немає. Зареєструйте першого."
        : $"Нікого не знайдено за запитом «{SearchText.Trim()}».";

    partial void OnSearchTextChanged(string value)
    {
        OnPropertyChanged(nameof(EmptyMessage));
        _ = SearchAfterPauseAsync();
    }

    [RelayCommand]
    private Task AppearingAsync() => SearchNowAsync(showSpinner: Members.Count == 0);

    [RelayCommand]
    private Task RetryAsync() => SearchNowAsync(showSpinner: true);

    protected Task SearchNowAsync(bool showSpinner)
    {
        ++_searchVersion;
        return LoadPageAsync(LoadMembersAsync, showSpinner);
    }

    private async Task SearchAfterPauseAsync()
    {
        var version = ++_searchVersion;
        if (SearchDelay > TimeSpan.Zero)
        {
            await Task.Delay(SearchDelay);
        }

        // Людина друкувала далі: цей пошук уже нікому не потрібен.
        if (version == _searchVersion)
        {
            await LoadPageAsync(LoadMembersAsync, showSpinner: false);
        }
    }

    private async Task<Result> LoadMembersAsync()
    {
        var term = SearchText;
        var result = await Sender.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers(term));
        if (result.IsSuccess && term == SearchText)
        {
            Members = result.Value.Select(m => new MemberRowViewModel(m)).ToList();
            State = Members.Count == 0 ? PageState.Empty : PageState.Content;
        }

        return result;
    }
}
