using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Forms;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.ViewModels.Members;

/// <summary>
/// Реєстрація клієнта (UC-06). Формат телефону і довжину імені перевіряють value objects домену,
/// унікальність телефону (BR-13) — сценарій. Форма лише ставить їхні повідомлення біля полів.
/// </summary>
public sealed partial class RegisterMemberViewModel : ViewModelBase
{
    private static readonly FieldErrors ErrorFields = new(new Dictionary<string, string>
    {
        ["Membership.Name"] = nameof(Name),
        ["Membership.Phone"] = nameof(Phone),
        ["BR-13"] = nameof(Phone),
    });

    private readonly ISender _sender;
    private readonly INavigator _navigator;

    public RegisterMemberViewModel(ISender sender, INavigator navigator, IDialogService dialogs, IErrorReporter errors)
        : base(dialogs, errors)
    {
        _sender = sender;
        _navigator = navigator;
        Title = "Новий клієнт";
        State = PageState.Content;
    }

    [ObservableProperty]
    public partial string Name { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? NameError { get; set; }

    [ObservableProperty]
    public partial string Phone { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PhoneError { get; set; }

    [ObservableProperty]
    public partial string? FormError { get; set; }

    public string PhoneHint { get; } = "Будь-який запис номера: 067 123 45 67 або +38 (067) 123-45-67";

    // Щойно людина почала виправляти поле, стара помилка біля нього вже вводить в оману.
    partial void OnNameChanged(string value) => NameError = null;

    partial void OnPhoneChanged(string value) => PhoneError = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        NameError = PhoneError = FormError = null;
        Guid memberId = default;
        var saved = await ExecuteAsync(
            async () =>
            {
                var result = await _sender.SendAsync<RegisterMember, MemberId>(new RegisterMember(Name, Phone));
                memberId = result.IsSuccess ? result.Value.Value : default;
                return result;
            },
            ShowErrorAsync);
        if (!saved)
        {
            return;
        }

        await Dialogs.ToastAsync($"Клієнта {Name.Trim()} зареєстровано");

        // «..» прибирає форму зі стека: кнопка «Назад» з картки клієнта поведе до списку, а не до порожньої форми.
        await _navigator.GoToAsync("../" + Routes.MemberDetails, new Dictionary<string, object>
        {
            [Routes.MemberIdParameter] = memberId,
        });
    }

    private Task ShowErrorAsync(Error error)
    {
        switch (ErrorFields.FieldFor(error))
        {
            case nameof(Name): NameError = error.Message; break;
            case nameof(Phone): PhoneError = error.Message; break;
            default: FormError = error.Message; break;
        }

        return Task.CompletedTask;
    }
}
