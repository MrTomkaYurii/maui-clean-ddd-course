using GymBooking.Application.Errors;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests.Scheduling;

public sealed class ScheduleSessionTests
{
    private static readonly DateTimeOffset Tuesday18 = TestApp.Monday9.AddDays(1).AddHours(9);

    [Fact]
    public async Task Scheduled_session_is_saved_and_its_id_returned()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall();

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", trainer.Id.Value, hall.Id.Value, Tuesday18, TimeSpan.FromHours(1), 12));

        result.ShouldSucceed();
        app.Store.Sessions.ShouldHaveSingleItem().Id.ShouldBe(result.Value);
        app.UnitOfWork.SaveCount.ShouldBe(1);
    }

    [Fact]
    public async Task Trainer_busy_at_the_same_time_is_a_conflict()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hallA = app.AddHall("Зал 1");
        var hallB = app.AddHall("Зал 2");
        app.AddSession(trainer, hallA, Tuesday18);

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Пілатес", trainer.Id.Value, hallB.Id.Value, Tuesday18.AddMinutes(30), TimeSpan.FromHours(1), 10));

        result.ShouldFailWith("BR-06");
        app.Store.Sessions.Count.ShouldBe(1);
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Session_that_started_long_before_still_counts_as_a_conflict()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall();
        var longSession = ClassSession.Schedule(
            SessionTitle.Create("Інтенсив").Value, trainer, hall,
            TimeSlot.Create(Tuesday18.AddHours(-3), TimeSpan.FromHours(4)).Value,
            Capacity.Create(10).Value, app.Clock.GetUtcNow()).Value;
        app.Store.Sessions.Add(longSession);

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", trainer.Id.Value, hall.Id.Value, Tuesday18.AddMinutes(-30), TimeSpan.FromHours(1), 10));

        result.ShouldFailWith("BR-06");
    }

    [Fact]
    public async Task Unknown_trainer_is_reported()
    {
        using var app = new TestApp();
        var hall = app.AddHall();

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", Guid.NewGuid(), hall.Id.Value, Tuesday18, TimeSpan.FromHours(1), 10));

        result.ShouldFailWith(ApplicationErrors.TrainerNotFound.Code);
    }

    [Fact]
    public async Task Value_object_rule_is_reported_with_its_own_code()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall();

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", trainer.Id.Value, hall.Id.Value, Tuesday18, TimeSpan.FromMinutes(5), 10));

        result.ShouldFailWith("Scheduling.Duration");
        app.UnitOfWork.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task Capacity_above_the_hall_limit_is_rejected_by_the_aggregate()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall(maxCapacity: 8);

        var result = await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", trainer.Id.Value, hall.Id.Value, Tuesday18, TimeSpan.FromHours(1), 12));

        result.ShouldFailWith("BR-14");
    }

    [Fact]
    public async Task Unit_of_work_takes_the_events_from_the_aggregate_after_saving()
    {
        using var app = new TestApp();
        var trainer = app.AddTrainer();
        var hall = app.AddHall();

        await app.Dispatcher.SendAsync<ScheduleSession, ClassSessionId>(
            new ScheduleSession("Йога", trainer.Id.Value, hall.Id.Value, Tuesday18, TimeSpan.FromHours(1), 12));

        app.Store.Sessions.Single().DomainEvents.ShouldBeEmpty();
        app.UnitOfWork.HandlerErrors.ShouldBeEmpty();
    }
}
