using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence.Conversions;

// Перетворювачі строго типізованих ідентифікаторів (лекція 1, розділ 1.17) на Guid і назад.
// Кожен — один рядок: обгортку знімають під час запису і надягають під час читання.
// Підключає їх GymBookingDbContext.ConfigureConventions для всіх властивостей відповідного типу.

internal sealed class ClassSessionIdConverter()
    : ValueConverter<ClassSessionId, Guid>(id => id.Value, value => new ClassSessionId(value));

internal sealed class BookingIdConverter()
    : ValueConverter<BookingId, Guid>(id => id.Value, value => new BookingId(value));

internal sealed class WaitlistEntryIdConverter()
    : ValueConverter<WaitlistEntryId, Guid>(id => id.Value, value => new WaitlistEntryId(value));

internal sealed class TrainerIdConverter()
    : ValueConverter<TrainerId, Guid>(id => id.Value, value => new TrainerId(value));

internal sealed class HallIdConverter()
    : ValueConverter<HallId, Guid>(id => id.Value, value => new HallId(value));

internal sealed class MemberIdConverter()
    : ValueConverter<MemberId, Guid>(id => id.Value, value => new MemberId(value));

internal sealed class MembershipIdConverter()
    : ValueConverter<MembershipId, Guid>(id => id.Value, value => new MembershipId(value));
