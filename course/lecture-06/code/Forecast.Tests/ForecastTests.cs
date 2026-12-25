using System.Net;
using System.Text;
using Forecast.Core;
using Forecast.Server;

namespace Forecast.Tests;

public sealed class ForecastTests : IDisposable
{
    private static readonly HttpRequestException NoNetwork = new(HttpRequestError.ConnectionError);
    private readonly Rig _rig = new();

    [Fact]
    public async Task Forecast_arrives_without_the_inner_details()
    {
        var answer = await _rig.Client().GetAsync("Чернівці");
        var raw = await _rig.Server.CreateClient().GetStringAsync("/api/v1/forecast/Чернівці");

        answer.Value!.Celsius.ShouldBe(-2);
        raw.ShouldNotContain("CV-0417");
    }

    [Fact]
    public async Task Unknown_city_is_a_refusal_with_a_code()
    {
        var answer = await _rig.Client().GetAsync("Атлантида");

        answer.Failure.ShouldBe(new Failure(
            Trouble.Refused, "Міста «Атлантида» немає в нашому списку.", "City.Unknown"));
    }

    [Fact]
    public async Task Reading_survives_two_broken_attempts()
    {
        _rig.Line = (attempt, send) => attempt <= 2 ? throw NoNetwork : send();

        var answer = await _rig.SkipPausesAsync(_rig.Client().GetAsync("Одеса"));

        answer.IsSuccess.ShouldBeTrue();
        _rig.Sent.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Lost_answer_does_not_become_a_second_report()
    {
        await _rig.SignInAsync();
        _rig.Line = async (attempt, send) =>
        {
            var response = await send();   // сервер уже записав
            return attempt == 1
                ? throw new HttpRequestException(HttpRequestError.ResponseEnded)
                : response;
        };

        var answer = await _rig.SkipPausesAsync(
            _rig.Client().ReportAsync("Чернівці", -3, Guid.NewGuid()));

        answer.Value!.Number.ShouldBe(1);
        _rig.Sent.Count.ShouldBe(2);
        _rig.Station.ReportCount.ShouldBe(1);
    }

    [Fact]
    public async Task Broken_field_comes_back_with_the_name_of_the_field()
    {
        await _rig.SignInAsync();

        var answer = await _rig.Client().ReportAsync("Чернівці", 400, Guid.NewGuid());

        answer.Failure!.Code.ShouldBe("Report.Celsius");
    }

    [Fact]
    public async Task Expired_access_token_is_renewed_without_the_person()
    {
        await _rig.SignInAsync();
        var old = _rig.Tokens.Saved!;
        _rig.Clock.Advance(Sessions.AccessLifetime + TimeSpan.FromSeconds(1));

        var answer = await _rig.Client().ReportAsync("Чернівці", -3, Guid.NewGuid());

        answer.IsSuccess.ShouldBeTrue();
        _rig.Tokens.Saved!.AccessToken.ShouldNotBe(old.AccessToken);
        _rig.Sent.ShouldBe(
            ["POST /api/v1/reports", "POST /api/v1/login/refresh", "POST /api/v1/reports"]);
    }

    [Fact]
    public async Task Rejected_refresh_token_asks_the_person_to_sign_in()
    {
        await _rig.Tokens.SaveAsync(new TokenPair("old", "old", DateTimeOffset.UtcNow));

        var answer = await _rig.Client().ReportAsync("Чернівці", -3, Guid.NewGuid());

        answer.Failure!.Kind.ShouldBe(Trouble.SignedOut);
        _rig.Tokens.Saved.ShouldBeNull();
    }

    [Fact]
    public async Task Login_page_of_a_cafe_is_not_our_forecast()
    {
        _rig.Line = (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)
        {
            Content = new StringContent(
                "<html>Погодьтеся з умовами</html>", Encoding.UTF8, "text/html"),
        });

        (await _rig.Client().GetAsync("Одеса")).Failure!.Kind.ShouldBe(Trouble.Server);
    }

    [Fact]
    public async Task Without_network_the_screen_shows_the_last_known_numbers()
    {
        var vm = new ForecastViewModel(_rig.Client(), new Memory());
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Notice.ShouldBeNull();

        _rig.Line = (_, _) => throw NoNetwork;
        await _rig.SkipPausesAsync(Run(vm));

        vm.Temperature.ShouldBe("−2°");
        vm.Notice!.ShouldStartWith("Дані за ");
        vm.Notice.ShouldEndWith("Немає зв'язку. Перевірте інтернет.");
    }

    private static async Task<bool> Run(ForecastViewModel vm)
    {
        await vm.LoadCommand.ExecuteAsync(null);
        return true;
    }

    public void Dispose() => _rig.Dispose();

    private sealed class Memory : ILastForecast
    {
        private readonly Dictionary<string, CityForecast> _saved = new(StringComparer.OrdinalIgnoreCase);

        public CityForecast? Load(string city) => _saved.GetValueOrDefault(city);

        public void Save(CityForecast forecast) => _saved[forecast.City] = forecast;
    }
}
