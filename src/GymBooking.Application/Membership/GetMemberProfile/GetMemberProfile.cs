using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.GetMemberProfile;

/// <summary>Ім'я, телефон і дата реєстрації клієнта для заголовка картки клієнта (лекція 5, розділ 5.11).</summary>
public sealed record GetMemberProfile(Guid MemberId) : IQuery<MemberProfileDto>;

public sealed record MemberProfileDto(Guid Id, string Name, string Phone, DateTimeOffset RegisteredAt);

public sealed class GetMemberProfileValidator : IValidator<GetMemberProfile>
{
    public IEnumerable<Error> Validate(GetMemberProfile request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return ValidationErrors.RequireId(request.MemberId, "клієнта");
    }
}

public sealed class GetMemberProfileHandler(IMemberRepository members) : IQueryHandler<GetMemberProfile, MemberProfileDto>
{
    public async Task<Result<MemberProfileDto>> HandleAsync(
        GetMemberProfile query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var member = await members.GetByIdAsync(new MemberId(query.MemberId), cancellationToken);
        return member is null
            ? ApplicationErrors.MemberNotFound
            : new MemberProfileDto(member.Id.Value, member.Name.Value, member.Phone.Value, member.RegisteredAt);
    }
}
