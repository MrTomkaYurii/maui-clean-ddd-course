using System.Linq.Expressions;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Domain.Scheduling;

/// <summary>
/// «Заняття відкрите для запису»: не скасоване і ще не почалося. Той самий критерій,
/// що й закритий метод <c>ClassSession.IsOpenBeforeStart</c>, але у формі, яку розуміє і C#, і EF Core.
/// Вільні місця сюди навмисно не входять: коли місць немає, клієнт стає в лист очікування,
/// тобто заняття все одно відкрите для запису (лекція 2, розділ 2.16).
/// </summary>
public sealed class SessionOpenForBooking(DateTimeOffset now) : Specification<ClassSession>
{
    public override Expression<Func<ClassSession, bool>> ToExpression() =>
        session => !session.IsCancelled && session.Slot.Start > now;
}
