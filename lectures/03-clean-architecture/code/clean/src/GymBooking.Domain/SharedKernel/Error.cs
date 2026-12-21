using System.Diagnostics.CodeAnalysis;

namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Помилка домену: порушене бізнес-правило або некоректне значення.
/// <see cref="Code"/> — номер правила з docs/design/08-use-cases.md (BR-02), інваріанта (I6)
/// або стабільна назва (Scheduling.TrainerInactive). За кодом від повідомлення на екрані
/// можна перейти до правила, сценарію і тесту.
/// </summary>
/// <param name="Code">Стабільний машинний код; на нього спираються тести і шар Application.</param>
/// <param name="Message">Повідомлення мовою адміністратора.</param>
[SuppressMessage(
    "Naming",
    "CA1716:Identifiers should not match keywords",
    Justification = "Error — ключове слово VB.NET, але рішення пишеться лише на C#, а назва Error усталена для шаблону Result.")]
public sealed record Error(string Code, string Message)
{
    /// <summary>Відсутність помилки; лише для успішного <see cref="Result"/>.</summary>
    public static readonly Error None = new(string.Empty, string.Empty);

    public override string ToString() => $"{Code}: {Message}";
}
