using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Domain.Scheduling;

namespace GymBooking.Application.Tests.Scheduling;

/// <summary>Вкладка «Студія» (лекція 7, розділ 7.8): тренери, зали і тренер, який більше не працює.</summary>
public sealed class StudioTests
{
    [Fact]
    public async Task Studio_lists_working_trainers_first_and_keeps_former_ones()
    {
        using var app = new TestApp();
        app.AddTrainer("Олена Коваль");
        app.AddTrainer("Андрій Савчук").Deactivate();
        app.AddTrainer("Ірина Мороз");
        app.AddHall("Малий зал", maxCapacity: 10);
        app.AddHall("Великий зал", maxCapacity: 20);

        var result = await app.Dispatcher.QueryAsync<GetStudio, StudioDto>(new GetStudio());

        result.ShouldSucceed();
        result.Value.Trainers.Select(t => (t.Name, t.IsActive)).ShouldBe(
            [("Ірина Мороз", true), ("Олена Коваль", true), ("Андрій Савчук", false)]);
        result.Value.Halls.Select(h => h.Name).ShouldBe(["Великий зал", "Малий зал"]);
    }

    [Fact]
    public async Task Deactivated_trainer_disappears_from_the_new_session_form()
    {
        using var app = new TestApp();
        var olena = app.AddTrainer("Олена Коваль");
        app.AddTrainer("Ірина Мороз");

        var result = await app.Dispatcher.SendAsync(new DeactivateTrainer(olena.Id.Value));

        result.ShouldSucceed();
        olena.IsActive.ShouldBeFalse();
        var form = await app.Dispatcher.QueryAsync<GetStudioResources, StudioResourcesDto>(new GetStudioResources());
        form.Value.Trainers.Select(t => t.Name).ShouldBe(["Ірина Мороз"]);
    }

    [Fact]
    public async Task Deactivating_twice_is_not_an_error()
    {
        using var app = new TestApp();
        var olena = app.AddTrainer();
        olena.Deactivate();

        var result = await app.Dispatcher.SendAsync(new DeactivateTrainer(olena.Id.Value));

        result.ShouldSucceed();
    }

    [Fact]
    public async Task Unknown_trainer_cannot_be_deactivated()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.SendAsync(new DeactivateTrainer(Guid.NewGuid()));

        result.ShouldFailWith("Scheduling.TrainerNotFound");
    }

    [Theory]
    [InlineData("Великий зал")]
    [InlineData("великий зал")]
    public async Task Two_halls_cannot_share_a_name(string name)
    {
        using var app = new TestApp();
        app.AddHall("Великий зал");

        var result = await app.Dispatcher.SendAsync<AddHall, HallId>(new AddHall(name, 15));

        result.ShouldFailWith("Scheduling.HallNameTaken");
        app.Store.Halls.Count.ShouldBe(1);
    }
}
