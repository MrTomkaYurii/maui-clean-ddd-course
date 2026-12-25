using CommunityToolkit.Mvvm.Messaging;
using GymBooking.Api.Endpoints;
using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Application.Abstractions.Persistence;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Application.Scheduling.MarkAttendance;
using GymBooking.Client;
using GymBooking.Domain.Scheduling;
using GymBooking.Presentation;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace GymBooking.Api.Tests;

/// <summary>
/// Застосунок і сервер разом, без телефона й мережі: клієнт складено тією самою реєстрацією,
/// що й у MauiProgram, а замість кабелю між ними обробник сервера в пам'яті.
/// </summary>
public sealed class ServerAppTests : IDisposable
{
    private readonly StudioApi _api = new();
    private readonly Cable _cable = new();
    private readonly MemoryTokens _tokens = new();
    private readonly WeakReferenceMessenger _messenger = new();
    private readonly ServiceProvider _app;

    public ServerAppTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<TimeProvider>(new FakeTimeProvider(DateTimeOffset.UtcNow));
        services.AddPresentation();
        services.AddSingleton<ITokenStore>(_tokens);
        services.AddSingleton<IMessenger>(_messenger);
        services.AddStudioServer(new Uri("http://localhost"));
        services.ConfigureHttpClientDefaults(http => http.ConfigurePrimaryHttpMessageHandler(() =>
            new Cable.Plug(_cable) { InnerHandler = _api.Server.CreateHandler() }));
        _app = services.BuildServiceProvider();
    }

    private ISender Sender => _app.GetRequiredService<ISender>();

    private IStudioAccount Account => _app.GetRequiredService<IStudioAccount>();

    private async Task SignInAsync() =>
        (await Account.SignInAsync("marina", "admin-demo-2027")).IsSuccess.ShouldBeTrue();

    [Fact]
    public async Task Same_command_books_a_client_through_the_server()
    {
        var admin = await _api.AdminAsync();
        var session = await admin.ScheduleYogaAsync(capacity: 1);
        var olena = await admin.RegisterAsync("Олена Шевчук", "+380501112233");
        var ihor = await admin.RegisterAsync("Ігор Мельник", "+380671234567");
        await SignInAsync();

        var first = await BookAsync(session, olena);
        var second = await BookAsync(session, ihor);

        first.Value.ShouldBeOfType<BookingOutcome.Booked>();
        second.Value.ShouldBe(new BookingOutcome.Waitlisted(1));
        var card = await Sender.QueryAsync<GetSessionDetails, SessionDetailsDto>(
            new GetSessionDetails(session));
        card.Value.Bookings.ShouldHaveSingleItem().MemberName.ShouldBe("Олена Шевчук");
    }

    [Fact]
    public async Task Refused_rule_keeps_its_code_and_text_all_the_way()
    {
        await SignInAsync();
        await RegisterAsync("Олена Шевчук", "0501112233");

        var again = await RegisterAsync("Олена Інша", "0501112233");

        again.Error.Code.ShouldBe("BR-13");
        again.Error.Message.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Wrong_password_is_a_refusal_and_not_an_exception()
    {
        var result = await Account.SignInAsync("marina", "wrong-password");

        result.Error.Message.ShouldBe("Логін або пароль неправильні.");
        Account.NeedsSignIn.ShouldBeTrue();
    }

    [Fact]
    public async Task Broken_connection_retries_a_read_and_never_a_write()
    {
        await SignInAsync();
        _cable.Sent.Clear();
        _cable.Fail = () => new HttpRequestException(HttpRequestError.ConnectionError);

        var write = await RegisterAsync("Олена Шевчук", "0501112233");
        write.Error.ShouldBe(ApiErrors.Offline);
        _cable.Sent.Count.ShouldBe(1);

        _cable.Sent.Clear();
        var reading = Sender.QueryAsync<SearchMembers, IReadOnlyList<Application.Membership.SearchMembers.MemberSummaryDto>>(
            new SearchMembers(null));
        await AdvanceUntilDoneAsync(reading);

        (await reading).Error.ShouldBe(ApiErrors.Offline);
        _cable.Sent.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Lost_answer_to_a_write_says_that_the_result_is_unknown()
    {
        await SignInAsync();
        _cable.Fail = () => new HttpRequestException(HttpRequestError.ResponseEnded);

        var write = await RegisterAsync("Олена Шевчук", "0501112233");

        write.Error.ShouldBe(ApiErrors.Unknown);
    }

    [Fact]
    public async Task Rejected_token_signs_out_and_tells_everyone_once()
    {
        await SignInAsync();
        var heard = new List<string>();
        _messenger.Register<SignedOutMessage>(this, (_, m) => heard.Add(m.Reason));
        _tokens.Saved = _tokens.Saved! with { Token = "not-a-token" };
        await _app.GetRequiredService<IAppInitializer>().InitializeAsync();

        var range = new GetSchedule(new DateOnly(2027, 1, 18), new DateOnly(2027, 1, 24));
        var result = await Sender.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(range);
        await Sender.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(range);

        result.Error.ShouldBe(ApiErrors.SignedOut);
        heard.ShouldHaveSingleItem();
        Account.NeedsSignIn.ShouldBeTrue();
        _tokens.Saved.ShouldBeNull();
    }

    [Fact]
    public async Task Trainer_is_told_that_clients_are_for_the_administrator()
    {
        (await Account.SignInAsync("koval", "trainer-demo-2027")).IsSuccess.ShouldBeTrue();

        (await RegisterAsync("Олена Шевчук", "0501112233")).Error.ShouldBe(ApiErrors.Forbidden);
    }

    [Fact]
    public async Task Conflict_stays_an_exception_as_it_was_with_the_local_database()
    {
        await SignInAsync();
        _cable.Answer = () => new HttpResponseMessage(HttpStatusCode.Conflict)
        {
            Content = JsonContent.Create(new { detail = "Дані щойно змінив інший користувач.", code = "Conflict" }),
        };

        var conflict = await Should.ThrowAsync<ConcurrencyConflictException>(
            () => Sender.SendAsync(new MarkAttendance(Guid.NewGuid(), Guid.NewGuid())));

        conflict.Message.ShouldBe("Дані щойно змінив інший користувач.");
    }

    [Fact]
    public void Every_message_of_the_application_has_a_route()
    {
        // Нова команда без маршруту має впасти тут, а не в руках адміністратора.
        var source = File.ReadAllText(Path.Combine(Root(), "src", "GymBooking.Client", "HttpSender.cs"));
        var messages = typeof(BookSession).Assembly.GetTypes()
            .Where(t => t.IsClass && t.IsPublic && t.GetInterfaces().Any(IsMessage))
            .Select(t => t.Name)
            .Except(["CheckVisitAllowance", "GetMemberNames"]);   // розмова контекстів усередині сервера

        messages.Where(name => !source.Contains($"{name} c =>") && !source.Contains($"{name} q =>") && !source.Contains($"{name} =>"))
            .ShouldBeEmpty();

        static bool IsMessage(Type i) =>
            i == typeof(ICommand) || (i.IsGenericType && (i.GetGenericTypeDefinition() == typeof(ICommand<>)
                || i.GetGenericTypeDefinition() == typeof(IQuery<>)));
    }

    private Task<Result<BookingOutcome>> BookAsync(Guid session, Guid member) =>
        Sender.SendAsync<BookSession, BookingOutcome>(new BookSession(session, member));

    private Task<Result<MemberId>> RegisterAsync(string name, string phone) =>
        Sender.SendAsync<RegisterMember, MemberId>(new RegisterMember(name, phone));

    /// <summary>Паузи між повторами минають за годинником тесту, а не насправді.</summary>
    private async Task AdvanceUntilDoneAsync(Task task)
    {
        var clock = (FakeTimeProvider)_app.GetRequiredService<TimeProvider>();
        for (var i = 0; i < 100 && !task.IsCompleted; i++)
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(10);
        }
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "GymBooking.slnx")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }

    public void Dispose()
    {
        _app.Dispose();
        _api.Dispose();
    }

    private sealed class MemoryTokens : ITokenStore
    {
        public AccessToken? Saved { get; set; }

        public Task<AccessToken?> LoadAsync() => Task.FromResult(Saved);

        public Task SaveAsync(AccessToken? token)
        {
            Saved = token;
            return Task.CompletedTask;
        }
    }

    /// <summary>«Кабель», який можна висмикнути посеред тесту.</summary>
    private sealed class Cable
    {
        public List<HttpMethod> Sent { get; } = [];

        public Func<Exception>? Fail { get; set; }

        public Func<HttpResponseMessage>? Answer { get; set; }

        public sealed class Plug(Cable cable) : DelegatingHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request, CancellationToken cancellationToken)
            {
                cable.Sent.Add(request.Method);
                if (cable.Fail is { } fail)
                {
                    throw fail();
                }

                return cable.Answer is { } answer
                    ? Task.FromResult(answer())
                    : base.SendAsync(request, cancellationToken);
            }
        }
    }
}
