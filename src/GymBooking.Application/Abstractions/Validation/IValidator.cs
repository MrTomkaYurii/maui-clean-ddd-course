using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Abstractions.Validation;

/// <summary>
/// Перевірка форми запиту до того, як обробник торкнеться репозиторіїв: порожні
/// ідентифікатори, відсутні обов'язкові поля, очевидно неможливі значення.
/// Бізнес-правила сюди не входять: їх перевіряють value objects і агрегати.
/// </summary>
/// <typeparam name="T">Тип команди або запиту.</typeparam>
public interface IValidator<in T>
{
    IEnumerable<Error> Validate(T request);
}
