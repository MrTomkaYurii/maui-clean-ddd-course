using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace GymBooking.Infrastructure.Persistence.Queries;

/// <summary>
/// Пошук клієнтів у SQL (версія 1.1, лекція 7, розділ 7.13). До версії 1.1 обробник шару застосунку
/// завантажував усіх клієнтів і відбирав їх у пам'яті. Тепер база повертає лише потрібну сторінку,
/// а регістр кирилиці враховано заздалегідь у колонці SearchKey. Контракт той самий, що й у
/// <see cref="SearchMembersHandler"/>, і це перевіряє контрактний тест.
/// </summary>
internal sealed class EfSearchMembersHandler(GymBookingDbContext db)
    : IQueryHandler<SearchMembers, IReadOnlyList<MemberSummaryDto>>
{
    public async Task<Result<IReadOnlyList<MemberSummaryDto>>> HandleAsync(
        SearchMembers query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var term = MemberSearch.Fold(MemberSearch.Normalize(query.Term));
        var members = db.Members.AsNoTracking();
        if (term.Length > 0)
        {
            // Contains над рядком SQLite перекладає як instr(SearchKey, @term) > 0.
            members = members.Where(m => EF.Property<string>(m, MemberSearchKey.PropertyName).Contains(term));
        }

        var rows = await members
            .OrderBy(m => EF.Property<string>(m, MemberSearchKey.SortPropertyName))
            .ThenBy(m => m.Id)
            .Take(query.Limit)
            .Select(m => new { m.Id, m.Name, m.Phone })
            .ToListAsync(cancellationToken);

        IReadOnlyList<MemberSummaryDto> result = rows
            .Select(r => new MemberSummaryDto(r.Id.Value, r.Name.Value, r.Phone.Value))
            .ToList();
        return Result.Success(result);
    }
}
