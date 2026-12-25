using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.Membership;

namespace GymBooking.Infrastructure.Persistence;

/// <summary>
/// Тіньові колонки для пошуку й сортування клієнтів у SQL (версія 1.1, лекція 7, розділ 7.13).
/// SQLite порівнює без урахування регістру лише латиницю, тож нижній регістр кирилиці
/// обчислює .NET і зберігає поруч з іменем. Домен про колонку не знає: це деталь збереження,
/// яка існує лише заради швидкого запиту.
/// </summary>
internal static class MemberSearchKey
{
    public const string PropertyName = "SearchKey";

    /// <summary>Друга тіньова колонка версії 1.1: ключ сортування за абеткою (див. MemberSearch.SortKey).</summary>
    public const string SortPropertyName = "SortKey";

    /// <summary>Ім'я (80) + роздільник + телефон (13) з запасом.</summary>
    public const int MaxLength = 100;

    /// <summary>
    /// Ім'я в нижньому регістрі і телефон, розділені символом нового рядка. Рядок пошуку не може
    /// містити нового рядка, тож збіг на межі імені й телефону неможливий.
    /// </summary>
    public static string For(Member member)
    {
        ArgumentNullException.ThrowIfNull(member);
        return MemberSearch.Fold(member.Name.Value) + "\n" + member.Phone.Value;
    }
}
