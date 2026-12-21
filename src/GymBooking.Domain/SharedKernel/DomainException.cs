namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Порушення бізнес-правила або інваріанта. Повідомлення написане мовою адміністратора,
/// а <see cref="Rule"/> містить номер правила з docs/design/08-use-cases.md (наприклад, BR-01),
/// щоб від помилки можна було перейти до правила, сценарію і тесту.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException()
    {
    }

    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public DomainException(string message, string? rule) : base(message) => Rule = rule;

    /// <summary>Код бізнес-правила (BR-xx) або інваріанта (I1…I6), якщо його можна назвати.</summary>
    public string? Rule { get; }
}
