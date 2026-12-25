using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.SearchMembers;

/// <summary>
/// Пошук клієнтів за частиною імені або телефону для екрана «Клієнти» і вибору клієнта
/// під час запису (лекція 5, розділ 5.16). Порожній рядок повертає перших клієнтів за українською абеткою
/// (з версії 1.1; до того порядок був за кодами Unicode, і «Ігор» стояв перед «Андрієм»).
/// </summary>
public sealed record SearchMembers(string? Term, int Limit = SearchMembersValidator.DefaultLimit)
    : IQuery<IReadOnlyList<MemberSummaryDto>>;

public sealed record MemberSummaryDto(Guid Id, string Name, string Phone);

public sealed class SearchMembersValidator : IValidator<SearchMembers>
{
    public const int DefaultLimit = 30;
    public const int MaxLimit = 100;
    public const int MaxTermLength = 50;

    public IEnumerable<Error> Validate(SearchMembers request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Limit is < 1 or > MaxLimit)
        {
            yield return new Error(ValidationErrors.Code, $"Кількість результатів має бути від 1 до {MaxLimit}.");
        }

        if (request.Term?.Length > MaxTermLength)
        {
            yield return new Error(ValidationErrors.Code, $"Рядок пошуку не довший за {MaxTermLength} символів.");
        }
    }
}

/// <summary>
/// Еталонний обробник: відбір у пам'яті поверх репозиторію. У застосунку з версії 1.1 його заміняє
/// EfSearchMembersHandler, який шукає в SQL за тіньовою колонкою SearchKey (лекція 7, розділ 7.13).
/// Перенести пошук у SQL «просто так» не вийшло б: LIKE і lower() у SQLite не знають регістру
/// кирилиці, тож «олена» не знайшла б «Олена». Обидва обробники мають однаковий контракт,
/// і це перевіряє контрактний тест.
/// </summary>
public sealed class SearchMembersHandler(IMemberRepository members)
    : IQueryHandler<SearchMembers, IReadOnlyList<MemberSummaryDto>>
{
    public async Task<Result<IReadOnlyList<MemberSummaryDto>>> HandleAsync(
        SearchMembers query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var term = MemberSearch.Fold(MemberSearch.Normalize(query.Term));
        IReadOnlyList<MemberSummaryDto> rows = (await members.ListAsync(cancellationToken))
            .Where(m => term.Length == 0
                || MemberSearch.Fold(m.Name.Value).Contains(term, StringComparison.Ordinal)
                || m.Phone.Value.Contains(term, StringComparison.Ordinal))
            .OrderBy(m => MemberSearch.SortKey(m.Name.Value), StringComparer.Ordinal)
            .ThenBy(m => m.Id.Value)
            .Take(query.Limit)
            .Select(m => new MemberSummaryDto(m.Id.Value, m.Name.Value, m.Phone.Value))
            .ToList();
        return Result.Success(rows);
    }
}

/// <summary>Спільні правила пошуку для еталонного обробника і моделі читання.</summary>
public static class MemberSearch
{
    /// <summary>Обрізає пробіли; телефон шукається без пробілів і дужок, як його вводять люди.</summary>
    public static string Normalize(string? term)
    {
        var trimmed = (term ?? string.Empty).Trim();
        return trimmed.Length > 0 && trimmed.All(c => char.IsDigit(c) || c is '+' or ' ' or '-' or '(' or ')')
            ? new string(trimmed.Where(c => char.IsDigit(c) || c == '+').ToArray())
            : trimmed;
    }

    /// <summary>
    /// Форма рядка для порівняння без урахування регістру. .NET знає регістр кирилиці, тож «Ї» стає «ї».
    /// Апострофи зводимо до одного: «Мар’яна» з типографським апострофом і «Мар'яна», набрана
    /// з клавіатури, мають знаходити одна одну.
    /// </summary>
    public static string Fold(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.ToLowerInvariant().Replace('\u2019', '\'').Replace('\u02BC', '\'').Replace('`', '\'');
    }

    private const string Alphabet = "абвгґдеєжзиіїйклмнопрстуфхцчшщьюя";

    /// <summary>
    /// Ключ сортування за українською абеткою, який правильно порівнюється побайтово (ORDINAL у .NET,
    /// BINARY у SQLite). У Unicode «Є», «І», «Ї» стоять перед «А», а «Ґ» — після «я», тож звичайне
    /// порівняння ставило б «Ігоря» на початок списку, а «Ґонту» в кінець. Кожна літера абетки
    /// замінюється символом із приватної області Unicode у порядку абетки; апостроф не впливає на порядок.
    /// </summary>
    public static string SortKey(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var folded = Fold(name);
        var key = new System.Text.StringBuilder(folded.Length);
        foreach (var c in folded)
        {
            var index = Alphabet.IndexOf(c, StringComparison.Ordinal);
            if (index >= 0)
            {
                key.Append((char)(0xE000 + index));
            }
            else if (c != '\'')
            {
                key.Append(c);
            }
        }

        return key.ToString();
    }
}
