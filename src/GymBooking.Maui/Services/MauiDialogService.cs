using GymBooking.Presentation.Services;

namespace GymBooking.Maui.Services;

/// <summary>
/// Адаптер діалогів. Підтвердження й запити — модальні вікна Shell; короткі повідомлення
/// про успіх — системний Toast на Android, щоб не змушувати людину натискати «OK» після кожної дії.
/// </summary>
internal sealed class MauiDialogService : IDialogService
{
    private const string Dismiss = "Зрозуміло";

    public Task AlertAsync(string title, string message) =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, Dismiss));

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Скасувати") =>
        MainThread.InvokeOnMainThreadAsync(() => Shell.Current.DisplayAlertAsync(title, message, accept, cancel));

    public Task<string?> PromptAsync(string title, string message, string accept, string placeholder, int maxLength) =>
        MainThread.InvokeOnMainThreadAsync(async () => (string?)await Shell.Current.DisplayPromptAsync(
            title, message, accept, "Скасувати", placeholder, maxLength, Keyboard.Text));

    public Task ToastAsync(string message) => MainThread.InvokeOnMainThreadAsync(() =>
    {
#if ANDROID
        // Toast на Android озвучує TalkBack, тож окреме оголошення не потрібне.
        Android.Widget.Toast.MakeText(Platform.AppContext, message, Android.Widget.ToastLength.Short)?.Show();
#else
        SemanticScreenReader.Announce(message);
#endif
    });
}
