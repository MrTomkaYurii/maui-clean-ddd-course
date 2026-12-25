using GymBooking.Domain.Scheduling;
using GymBooking.Domain.Scheduling.Events;
using GymBooking.Infrastructure.Persistence.Outbox;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Сумісність подій: рядки нижче записала версія 1.0, і вони можуть чекати доставки в момент оновлення.
/// Текст зафіксовано в тесті навмисно. Якщо хтось перейменує поле події, цей тест стане червоним.
/// </summary>
public sealed class EventCompatibilityTests
{
    private const string AttendanceV10 = """
        {"SessionId":{"Value":"0198f0c2-0000-7000-8000-000000000001"},
         "BookingId":{"Value":"0198f0c2-0000-7000-8000-000000000002"},
         "MemberId":{"Value":"0198f0c2-0000-7000-8000-000000000003"},
         "SessionDate":"2027-02-02","MarkedAt":"2027-02-02T19:10:00+02:00"}
        """;

    [Fact]
    public void Attendance_written_by_version_1_0_is_still_understood()
    {
        var restored = OutboxSerializer.Deserialize(nameof(AttendanceMarked), AttendanceV10)
            .ShouldBeOfType<AttendanceMarked>();

        restored.SessionDate.ShouldBe(new DateOnly(2027, 2, 2));
        restored.BookingId.Value.ShouldBe(Guid.Parse("0198f0c2-0000-7000-8000-000000000002"));
        restored.StartTime.ShouldBeNull();
    }

    [Fact]
    public void Attendance_written_by_version_1_1_carries_the_hour()
    {
        var original = new AttendanceMarked(
            ClassSessionId.New(), BookingId.New(), MemberId.New(),
            new DateOnly(2027, 2, 2), SqliteApp.Tuesday18, new TimeOnly(18, 0));

        var (type, payload) = OutboxSerializer.Serialize(original);

        payload.ShouldContain("\"StartTime\":\"18:00:00\"");
        OutboxSerializer.Deserialize(type, payload).ShouldBe(original);
    }
}
