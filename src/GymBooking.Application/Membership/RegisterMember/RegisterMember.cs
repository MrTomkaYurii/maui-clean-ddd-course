using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Errors;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application.Membership.RegisterMember;

/// <summary>Зареєструвати клієнта.</summary>
public sealed record RegisterMember(string Name, string Phone) : ICommand<MemberId>;

/// <summary>
/// Правило BR-13 «один телефон — один клієнт» стосується всіх клієнтів, а агрегат бачить
/// лише себе, тому унікальність перевіряє сценарій. Від одночасної реєстрації двох
/// клієнтів з одним номером страхує унікальний індекс у базі (лекція 2, розділ 2.12).
/// </summary>
public sealed class RegisterMemberHandler(IMemberRepository members, IUnitOfWork unitOfWork, TimeProvider time)
    : ICommandHandler<RegisterMember, MemberId>
{
    public async Task<Result<MemberId>> HandleAsync(RegisterMember command, CancellationToken cancellationToken = default)
    {
        var name = PersonName.Create(command.Name);
        if (name.IsFailure)
        {
            return name.Error;
        }

        var phone = PhoneNumber.Create(command.Phone);
        if (phone.IsFailure)
        {
            return phone.Error;
        }

        if (await members.GetByPhoneAsync(phone.Value, cancellationToken) is not null)
        {
            return ApplicationErrors.PhoneAlreadyRegistered;
        }

        var member = Member.Register(name.Value, phone.Value, time.GetUtcNow());
        members.Add(member);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return member.Id;
    }
}
