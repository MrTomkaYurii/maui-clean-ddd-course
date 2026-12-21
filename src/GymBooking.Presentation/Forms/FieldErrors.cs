using GymBooking.Domain.SharedKernel;

namespace GymBooking.Presentation.Forms;

/// <summary>
/// Розподіл помилок сценарію між полями форми. Правила перевіряє лише домен і шар застосунку:
/// ViewModel не дублює їх, а за кодом помилки вирішує, біля якого поля показати повідомлення.
/// Помилка з невідомим кодом показується над кнопкою збереження.
/// </summary>
public sealed class FieldErrors(IReadOnlyDictionary<string, string> fieldByCode)
{
    public const string Form = "";

    public string FieldFor(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return fieldByCode.TryGetValue(error.Code, out var field) ? field : Form;
    }
}
