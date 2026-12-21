namespace GymBooking.Presentation.Services;

/// <summary>
/// Діалоги і короткі повідомлення. ViewModel лише каже, що показати; як саме це виглядає
/// на Android чи Windows, вирішує реалізація в проєкті MAUI.
/// </summary>
public interface IDialogService
{
    Task AlertAsync(string title, string message);

    /// <returns><c>true</c>, якщо людина обрала <paramref name="accept"/>.</returns>
    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Скасувати");

    /// <returns>Введений текст або <c>null</c>, якщо людина відмовилася.</returns>
    Task<string?> PromptAsync(string title, string message, string accept, string placeholder, int maxLength);

    /// <summary>Коротке повідомлення про успіх, яке зникає саме і не вимагає дії.</summary>
    Task ToastAsync(string message);
}
