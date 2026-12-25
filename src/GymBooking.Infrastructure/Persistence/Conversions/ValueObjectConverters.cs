using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GymBooking.Infrastructure.Persistence.Conversions;

// Value objects з одним значенням зберігаються в одній колонці.
// Під час читання значення знову проходить фабрику Create: якщо в базі опинилися дані,
// що не задовольняють правило (наприклад, після зміни правила), завантаження впаде
// з винятком, і порушення не пройде в домен непоміченим. Ціну цього рішення і
// альтернативу обговорює лекція 2, розділ 2.12.

internal sealed class SessionTitleConverter()
    : ValueConverter<SessionTitle, string>(v => v.Value, s => SessionTitle.Create(s).Value);

internal sealed class TrainerNameConverter()
    : ValueConverter<TrainerName, string>(v => v.Value, s => TrainerName.Create(s).Value);

internal sealed class HallNameConverter()
    : ValueConverter<HallName, string>(v => v.Value, s => HallName.Create(s).Value);

internal sealed class CapacityConverter()
    : ValueConverter<Capacity, int>(v => v.Value, i => Capacity.Create(i).Value);

internal sealed class PersonNameConverter()
    : ValueConverter<PersonName, string>(v => v.Value, s => PersonName.Create(s).Value);

internal sealed class PhoneNumberConverter()
    : ValueConverter<PhoneNumber, string>(v => v.Value, s => PhoneNumber.Create(s).Value);
