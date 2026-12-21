// Простір імен Xunit.Sdk обрано свідомо: так звіт xUnit показує лише текст повідомлення,
// без назви типу винятку, як для власних перевірок xUnit.
namespace Xunit.Sdk;

/// <summary>
/// Невиконана вимога. Стек викликів прихований: студентові він нічого не каже,
/// а повідомлення вже називає, що не так і де дивитися.
/// </summary>
public sealed class CourseCheckException(string message) : XunitException(message), IAssertionException
{
    public override string? StackTrace => null;
}
