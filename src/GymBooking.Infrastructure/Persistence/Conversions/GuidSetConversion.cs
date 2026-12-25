using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence.Conversions;

/// <summary>
/// Множина ідентифікаторів в одній текстовій колонці: «id1,id2,...».
/// </summary>
/// <remarks>
/// EF Core вміє зберігати колекції примітивів, але лише впорядковані (масиви і списки).
/// Домен свідомо тримає <see cref="HashSet{T}"/>: правило I3 перевіряє «чи вже списано за цей запис»,
/// і множина відповідає на це питання найпрямішим способом. Тому множину перетворюємо самі.
/// Перетворювача мало: <see cref="Comparer"/> пояснює трекеру, як порівнювати множини за вмістом.
/// Без нього трекер порівняв би посилання на один і той самий об'єкт, не помітив би доданого
/// елемента, і списаний візит не потрапив би в базу (лекція 2, розділ 2.12).
/// </remarks>
internal static class GuidSetConversion
{
    public static readonly ValueConverter<HashSet<Guid>, string> Converter = new(
        set => string.Join(',', set.Order()),
        text => text.Length == 0
            ? new HashSet<Guid>()
            : text.Split(',', StringSplitOptions.None).Select(Guid.Parse).ToHashSet());

    public static readonly ValueComparer<HashSet<Guid>> Comparer = new(
        (left, right) => left!.SetEquals(right!),
        set => set.Aggregate(0, (hash, id) => hash ^ id.GetHashCode()),
        set => set.ToHashSet());
}
