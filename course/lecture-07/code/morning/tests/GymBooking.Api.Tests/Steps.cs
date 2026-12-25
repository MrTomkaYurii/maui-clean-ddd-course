using GymBooking.Api.Endpoints;

namespace GymBooking.Api.Tests;

/// <summary>Підготовка студії тими самими запитами, які надсилає застосунок.</summary>
internal static class Steps
{
    public static async Task<Guid> CreateAsync(this HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<CreatedId>())!.Id;
    }

    public static async Task<Guid> ScheduleYogaAsync(this HttpClient admin, int capacity = 10, DateTimeOffset? start = null)
    {
        var trainer = await admin.CreateAsync("/api/trainers", new AddTrainerRequest("Олена Коваль"));
        var hall = await admin.CreateAsync("/api/halls", new AddHallRequest("Малий зал", 10));
        return await admin.CreateAsync("/api/sessions", new ScheduleSessionRequest(
            "Ранкова йога", trainer, hall, start ?? Tomorrow, 60, capacity));
    }

    public static async Task<Guid> RegisterAsync(this HttpClient admin, string name, string phone, bool withMembership = true)
    {
        var member = await admin.CreateAsync("/api/members", new RegisterMemberRequest(name, phone));
        if (withMembership)
        {
            await admin.CreateAsync($"/api/members/{member}/memberships",
                new PurchaseRequest("Стандарт", 8, 30, DateOnly.FromDateTime(DateTime.Today)));
        }

        return member;
    }

    public static DateTimeOffset Tomorrow { get; } = new(DateTime.UtcNow.Date.AddDays(1).AddHours(9), TimeSpan.Zero);
}
