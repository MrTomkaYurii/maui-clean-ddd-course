using GymBooking.Application.Scheduling.GetStudioResources;

namespace GymBooking.Application.Tests.Scheduling;

public sealed class StudioResourcesTests
{
    [Fact]
    public async Task Form_gets_active_trainers_and_halls_in_alphabetical_order()
    {
        using var app = new TestApp();
        app.AddTrainer("Олена Коваль");
        app.AddTrainer("Андрій Савчук");
        app.AddTrainer("Тарас Гнатюк").Deactivate();
        app.AddHall("Зал 2", maxCapacity: 12);
        app.AddHall("Великий зал", maxCapacity: 30);

        var result = await app.Dispatcher.QueryAsync<GetStudioResources, StudioResourcesDto>(new GetStudioResources());

        result.ShouldSucceed();
        result.Value.Trainers.Select(t => t.Name).ShouldBe(["Андрій Савчук", "Олена Коваль"]);
        result.Value.Halls.Select(h => (h.Name, h.MaxCapacity)).ShouldBe([("Великий зал", 30), ("Зал 2", 12)]);
    }
}
