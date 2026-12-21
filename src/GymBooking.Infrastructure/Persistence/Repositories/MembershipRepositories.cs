using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;
using MembershipAggregate = GymBooking.Domain.Membership.Membership;

namespace GymBooking.Infrastructure.Persistence.Repositories;

internal sealed class EfMemberRepository(GymBookingDbContext db) : IMemberRepository
{
    public Task<Member?> GetByIdAsync(MemberId id, CancellationToken cancellationToken = default) =>
        db.Members.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    /// <summary>
    /// Порівняння value object з параметром: EF Core застосує перетворювач до параметра
    /// і порівняє рядки в SQL, тож працює унікальний індекс за телефоном.
    /// </summary>
    public Task<Member?> GetByPhoneAsync(PhoneNumber phone, CancellationToken cancellationToken = default) =>
        db.Members.SingleOrDefaultAsync(m => m.Phone == phone, cancellationToken);

    public async Task<IReadOnlyList<Member>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.Members.ToListAsync(cancellationToken);

    /// <summary>Contains над переліком стає в SQL умовою IN: база відбирає лише потрібних клієнтів.</summary>
    public async Task<IReadOnlyList<Member>> ListByIdsAsync(
        IReadOnlyCollection<MemberId> ids, CancellationToken cancellationToken = default) =>
        await db.Members.Where(m => ids.Contains(m.Id)).ToListAsync(cancellationToken);

    public void Add(Member member) => db.Members.Add(member);
}

internal sealed class EfMembershipRepository(GymBookingDbContext db) : IMembershipRepository
{
    public Task<MembershipAggregate?> GetByIdAsync(MembershipId id, CancellationToken cancellationToken = default) =>
        db.Memberships.SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    public async Task<IReadOnlyList<MembershipAggregate>> ListForMemberAsync(
        MemberId memberId, CancellationToken cancellationToken = default) =>
        await db.Memberships
            .Where(m => m.MemberId == memberId)
            .OrderBy(m => m.Validity.Start)
            .ToListAsync(cancellationToken);

    public void Add(MembershipAggregate membership) => db.Memberships.Add(membership);
}
