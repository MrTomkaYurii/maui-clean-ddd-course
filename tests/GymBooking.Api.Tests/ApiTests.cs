using System.Text.Json;
using GymBooking.Api.Endpoints;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;

namespace GymBooking.Api.Tests;

public sealed class ApiTests : IDisposable
{
    private readonly StudioApi _api = new();

    [Fact]
    public async Task Without_a_token_the_schedule_is_closed()
    {
        var response = await _api.CreateClient().GetAsync("/api/schedule?from=2027-01-18&to=2027-01-24");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("marina", "wrong-password")]
    [InlineData("nobody", "admin-demo-2027")]
    public async Task Wrong_login_and_wrong_password_get_the_same_answer(string login, string password)
    {
        var response = await _api.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(login, password));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await ProblemAsync(response)).GetProperty("detail").GetString().ShouldBe("Логін або пароль неправильні.");
    }

    [Fact]
    public async Task Booking_travels_through_http_to_the_database_and_back()
    {
        var admin = await _api.AdminAsync();
        var session = await admin.ScheduleYogaAsync(capacity: 1);
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233");
        var ihor = await admin.RegisterAsync("Ігор Мельник", "+380671234567");

        var first = await BookAsync(admin, session, olena);
        var second = await BookAsync(admin, session, ihor);

        first.ShouldBe(new BookingResponse(BookingStatus.Booked, null));
        second.ShouldBe(new BookingResponse(BookingStatus.Waitlisted, 1));
        var card = await admin.GetFromJsonAsync<SessionDetailsDto>($"/api/sessions/{session}", StudioApi.Json);
        card!.Bookings.ShouldHaveSingleItem().MemberName.ShouldBe("Олена Шевчук");
        card.Waitlist.ShouldHaveSingleItem().MemberName.ShouldBe("Ігор Мельник");
    }

    [Fact]
    public async Task Refused_rule_becomes_422_with_the_code_of_the_rule()
    {
        var admin = await _api.AdminAsync();
        var session = await admin.ScheduleYogaAsync();
        var member = await admin.RegisterAsync("Олена Шевчук", "+380501112233", withMembership: false);

        var response = await admin.PostAsJsonAsync(
            $"/api/sessions/{session}/bookings", new BookingRequest(member));

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await ProblemAsync(response)).GetProperty("code").GetString().ShouldBe("BR-07");
    }

    [Fact]
    public async Task Broken_form_is_400_and_missing_session_is_404()
    {
        var admin = await _api.AdminAsync();

        var form = await admin.GetAsync("/api/schedule?from=2027-01-24&to=2027-01-18");
        var missing = await admin.GetAsync($"/api/sessions/{Guid.NewGuid()}");

        form.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(form)).GetProperty("code").GetString().ShouldBe("Validation");
        missing.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Trainer_sees_the_schedule_but_not_the_clients()
    {
        var trainer = await _api.TrainerAsync();

        var schedule = await trainer.GetAsync("/api/schedule?from=2027-01-18&to=2027-01-24");
        var members = await trainer.GetAsync("/api/members");

        schedule.StatusCode.ShouldBe(HttpStatusCode.OK);
        members.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task New_session_answers_201_with_its_address()
    {
        var admin = await _api.AdminAsync();
        var trainer = await admin.CreateAsync("/api/trainers", new AddTrainerRequest("Олена Коваль"));
        var hall = await admin.CreateAsync("/api/halls", new AddHallRequest("Малий зал", 10));

        var response = await admin.PostAsJsonAsync("/api/sessions",
            new ScheduleSessionRequest("Пілатес", trainer, hall, Steps.Tomorrow, 60, 8));

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var card = await admin.GetFromJsonAsync<SessionDetailsDto>(response.Headers.Location, StudioApi.Json);
        card!.Summary.Title.ShouldBe("Пілатес");
        card.Summary.Status.ShouldBe(SessionStatus.Scheduled);
    }

    [Fact]
    public async Task Two_requests_for_the_last_place_never_overbook()
    {
        var admin = await _api.AdminAsync();
        var session = await admin.ScheduleYogaAsync(capacity: 1);
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233");
        var ihor = await admin.RegisterAsync("Ігор Мельник", "+380671234567");

        var answers = await Task.WhenAll(
            admin.PostAsJsonAsync($"/api/sessions/{session}/bookings", new BookingRequest(olena)),
            admin.PostAsJsonAsync($"/api/sessions/{session}/bookings", new BookingRequest(ihor)));

        // Другий або став у чергу, або дізнався про одночасну зміну. Третього не дано.
        answers.ShouldAllBe(a =>
            a.StatusCode == HttpStatusCode.OK || a.StatusCode == HttpStatusCode.Conflict);
        var card = await admin.GetFromJsonAsync<SessionDetailsDto>(
            $"/api/sessions/{session}", StudioApi.Json);
        card!.Bookings.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Health_is_answered_without_a_token()
    {
        var response = await _api.CreateClient().GetAsync("/health");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).ShouldBe("Healthy");
    }

    [Fact]
    public async Task OpenApi_describes_every_route()
    {
        var document = await _api.CreateClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var paths = document.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        paths.ShouldContain("/api/sessions/{id}/bookings");
        paths.ShouldContain("/api/auth/login");
        paths.Count.ShouldBe(18);
    }

    private static async Task<BookingResponse?> BookAsync(HttpClient client, Guid session, Guid member)
    {
        var response = await client.PostAsJsonAsync($"/api/sessions/{session}/bookings", new BookingRequest(member));
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return await response.Content.ReadFromJsonAsync<BookingResponse>(StudioApi.Json);
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public void Dispose() => _api.Dispose();
}
