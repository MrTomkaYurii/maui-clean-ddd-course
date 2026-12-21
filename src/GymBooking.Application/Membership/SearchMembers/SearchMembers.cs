using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.SearchMembers;

/// <summary>
/// Пошук клієнтів за частиною імені або телефону для екрана «Клієнти» і вибору клієнта
/// під час запису (лекція 6). Порожній рядок повертає перших клієнтів за абеткою.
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
/// Відбір у пам'яті поверх репозиторію. Для студії з кількома сотнями клієнтів цього досить.
/// Перенести пошук у SQL не так просто, як здається: LIKE і lower() у SQLite не знають регістру
/// кирилиці, тож «олена» не знайде «Олена». Як це розв'язати тіньовою колонкою для пошуку
/// і контрактним тестом, розбирає практичне завдання лекції 6.
/// </summary>
public sealed class SearchMembersHandler(IMemberRepository members)
    : IQueryHandler<SearchMembers, IReadOnlyList<MemberSummaryDto>>
{
    public async Task<Result<IReadOnlyList<MemberSummaryDto>>> HandleAsync(
        SearchMembers query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var term = MemberSearch.Normalize(query.Term);
        IReadOnlyList<MemberSummaryDto> rows = (await members.ListAsync(cancellationToken))
            .Where(m => term.Length == 0
                || m.Name.Value.Contains(term, StringComparison.OrdinalIgnoreCase)
                || m.Phone.Value.Contains(term, StringComparison.Ordinal))
            .OrderBy(m => m.Name.Value, StringComparer.Ordinal)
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
}
