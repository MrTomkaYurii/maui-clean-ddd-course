using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Errors;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Domain.Membership;

namespace GymBooking.Workshop.Step45_Checks;

/// <summary>НЕ РОБІТЬ ТАК. Валідатор пішов до сховища по правило BR-13.</summary>
public sealed class GreedyValidator(IMemberRepository members) : IValidator<RegisterMember>
{
    public IEnumerable<Error> Validate(RegisterMember request)
    {
        var phone = PhoneNumber.Create(request.Phone);
        if (phone.IsSuccess && members.GetByPhoneAsync(phone.Value).GetAwaiter().GetResult() is not null)
        {
            yield return ApplicationErrors.PhoneAlreadyRegistered;
        }
    }
}
