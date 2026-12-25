namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Тип, який уміє створити свій невдалий варіант. Статичний метод інтерфейсу дає змогу узагальненому
/// коду повернути і <see cref="Result"/>, і <see cref="Result{TValue}"/> без рефлексії.
/// </summary>
/// <typeparam name="TSelf">Сам тип результату.</typeparam>
public interface IFailable<TSelf>
    where TSelf : IFailable<TSelf>
{
#pragma warning disable CA1000 // Статичний член потрібен саме тут: його викликають через параметр типу.
    static abstract TSelf Fail(Error reason);
#pragma warning restore CA1000
}
