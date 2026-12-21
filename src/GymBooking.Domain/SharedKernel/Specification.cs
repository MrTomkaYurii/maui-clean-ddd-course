using System.Linq.Expressions;

namespace GymBooking.Domain.SharedKernel;

/// <summary>
/// Специфікація: іменований бізнес-критерій над об'єктом домену (лекція 3, визначення 3.21).
/// Критерій записано один раз як дерево виразу. Звідси два способи використання:
/// <see cref="IsSatisfiedBy"/> перевіряє об'єкт у пам'яті, а <see cref="ToExpression"/>
/// передається в <c>Where</c>, і EF Core перекладає те саме дерево в SQL (лекція 5, розділ 2.5).
/// </summary>
/// <remarks>
/// У виразі можна згадувати лише збережені дані: властивості, обчислені в C#
/// (наприклад, <c>ClassSession.FreePlaces</c>), EF Core перекласти не зможе.
/// </remarks>
public abstract class Specification<T>
{
    private Func<T, bool>? _compiled;

    public abstract Expression<Func<T, bool>> ToExpression();

    /// <summary>Перевірка в пам'яті. Скомпільований делегат кешується в екземплярі.</summary>
    public bool IsSatisfiedBy(T candidate)
    {
        _compiled ??= ToExpression().Compile();
        return _compiled(candidate);
    }

    /// <summary>Обидві умови разом. Результат теж специфікація, тож її можна комбінувати далі.</summary>
    public Specification<T> And(Specification<T> other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return new AndSpecification(this, other);
    }

    /// <summary>
    /// Кон'юнкція двох дерев. Параметр правого виразу замінюється параметром лівого:
    /// без цієї заміни у дереві було б два різні параметри, і EF Core не зміг би його перекласти.
    /// </summary>
    private sealed class AndSpecification(Specification<T> left, Specification<T> right) : Specification<T>
    {
        public override Expression<Func<T, bool>> ToExpression()
        {
            var leftExpression = left.ToExpression();
            var rightExpression = right.ToExpression();
            var parameter = leftExpression.Parameters[0];
            var rightBody = new ReplaceParameter(rightExpression.Parameters[0], parameter).Visit(rightExpression.Body);
            return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(leftExpression.Body, rightBody), parameter);
        }
    }

    private sealed class ReplaceParameter(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node;
    }
}
