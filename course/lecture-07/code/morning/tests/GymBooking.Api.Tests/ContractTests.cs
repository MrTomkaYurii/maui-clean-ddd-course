using System.Net;
using System.Net.Http.Json;
using System.Text;
using GymBooking.Application.Membership.GetMemberMemberships;

namespace GymBooking.Api.Tests;

/// <summary>
/// Що надсилає і чого чекає телефон, на якому досі версія 1.0. Тексти запитів справжні й не оновлюються:
/// якщо тест почервонів, змінюють сервер, а не тест.
/// </summary>
public sealed class ContractTests : IDisposable
{
    private readonly StudioApi _api = new();

    [Fact]
    public async Task Phone_with_version_1_0_still_sells_a_membership()
    {
        var admin = await _api.AdminAsync();
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233", withMembership: false);

        var response = await admin.PostAsync(
            $"/api/members/{olena}/memberships",
            new StringContent(
                """{"planName":"Стандарт","visits":8,"durationDays":30,"startDate":"2027-02-01"}""",
                Encoding.UTF8,
                "application/json"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var sold = await admin.GetFromJsonAsync<List<MembershipDto>>(
            $"/api/members/{olena}/memberships", StudioApi.Json);
        sold!.ShouldHaveSingleItem().StartsBefore.ShouldBeNull();
    }

    [Fact]
    public async Task Answer_keeps_every_name_version_1_0_reads()
    {
        var admin = await _api.AdminAsync();
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233");

        var json = await admin.GetStringAsync($"/api/members/{olena}/memberships");

        foreach (var name in (string[])["planName", "totalVisits", "remainingVisits", "validFrom", "validTo", "status"])
        {
            json.ShouldContain($"\"{name}\":");
        }
    }

    [Fact]
    public async Task Evening_is_refused_even_when_the_phone_knows_nothing_about_mornings()
    {
        var admin = await _api.AdminAsync();
        var evening = await admin.ScheduleYogaAsync(start: Steps.Tomorrow.AddHours(8));
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233", withMembership: false);
        await admin.CreateAsync($"/api/members/{olena}/memberships", new
        {
            planName = "Ранковий", visits = 8, durationDays = 30,
            startDate = DateOnly.FromDateTime(DateTime.UtcNow), startsBefore = "12:00:00",
        });

        var response = await admin.PostAsJsonAsync(
            $"/api/sessions/{evening}/bookings", new { memberId = olena });

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        (await response.Content.ReadAsStringAsync()).ShouldContain("не діє на заняття");
    }

    public void Dispose() => _api.Dispose();
}
