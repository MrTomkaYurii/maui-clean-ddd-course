using GymBooking.Application;
using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Application.Scheduling.GetSchedule;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Infrastructure;
using GymBooking.Presentation;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.ViewModels.Members;
using GymBooking.Presentation.ViewModels.Schedule;
using GymBooking.Presentation.ViewModels.Startup;
using GymBooking.Presentation.ViewModels.Studio;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Infrastructure.Tests;

/// <summary>
/// Перевірка composition root без телефона (лекція 5, розділ 5.11). MAUI-проєкт тут не збирається,
/// тому порти інтерфейсу підмінено заглушками; решта реєстрацій — ті самі, що в MauiProgram.
/// ValidateOnBuild знаходить пропущену реєстрацію ще під час побудови контейнера, а не тоді,
/// коли людина вперше відкриє екран.
/// </summary>
public sealed class CompositionTests
{
    public static TheoryData<Type> ViewModels =>
    [
        typeof(StartupViewModel),
        typeof(SignInViewModel),
        typeof(ScheduleViewModel),
        typeof(SessionDetailsViewModel),
        typeof(NewSessionViewModel),
        typeof(MembersViewModel),
        typeof(MemberPickerViewModel),
        typeof(MemberDetailsViewModel),
        typeof(RegisterMemberViewModel),
        typeof(PurchaseMembershipViewModel),
        typeof(FreezeMembershipViewModel),
        typeof(StudioViewModel),
        typeof(NewTrainerViewModel),
        typeof(NewHallViewModel),
    ];

    [Theory]
    [MemberData(nameof(ViewModels))]
    public void Every_view_model_resolves_from_the_real_container(Type viewModel)
    {
        using var provider = BuildProvider();

        provider.GetRequiredService(viewModel).ShouldNotBeNull();
    }

    [Fact]
    public void View_models_are_transient_so_screens_do_not_share_state()
    {
        using var provider = BuildProvider();

        provider.GetRequiredService<ScheduleViewModel>()
            .ShouldNotBeSameAs(provider.GetRequiredService<ScheduleViewModel>());
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplication().AddInfrastructure("Data Source=:memory:").AddPresentation();
        services.AddSingleton<INavigator, NullUi>();
        services.AddSingleton<IDialogService, NullUi>();
        services.AddSingleton<IErrorReporter, NullUi>();
        services.AddSingleton<IAppInitializer, NullUi>();
        services.AddSingleton<IAppVersion, NullUi>();
        services.AddSingleton<IDiagnostics, NullUi>();
        services.AddSingleton<IThemeService, NullUi>();
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    private sealed class NullUi : INavigator, IDialogService, IErrorReporter, IAppInitializer, IAppVersion, IDiagnostics, IThemeService
    {
        public ThemeChoice Current => ThemeChoice.System;

        public void Apply(ThemeChoice choice)
        {
        }

        public string DisplayVersion => "1.0";

        public string Build => "1";

        public Task<bool> ShareLogAsync() => Task.FromResult(false);

        public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync() => Task.CompletedTask;

        public Task AlertAsync(string title, string message) => Task.CompletedTask;

        public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Скасувати") => Task.FromResult(true);

        public Task<string?> PromptAsync(string title, string message, string accept, string placeholder, int maxLength) =>
            Task.FromResult<string?>(null);

        public Task ToastAsync(string message) => Task.CompletedTask;

        public void Report(Exception exception, string operation)
        {
        }

        public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}

/// <summary>
/// Демонстраційні дані проходять ті самі сценарії, що й дії з екранів, тож якщо правило домену
/// зміниться, цей тест покаже, що застосунок більше не стартує з наповненим розкладом.
/// </summary>
public sealed class DemoStudioSeederTests
{
    [Fact]
    public async Task Empty_studio_gets_a_week_of_classes_and_a_full_class_with_a_waitlist()
    {
        await using var app = await SqliteApp.StartAsync();
        var seeder = new DemoStudioSeeder(new ScopedSender(app.ScopeFactory), app.Clock);

        await seeder.SeedIfEmptyAsync();

        var resources = (await app.QueryAsync<GetStudioResources, StudioResourcesDto>(new GetStudioResources())).Value;
        resources.Trainers.Count.ShouldBe(3);
        resources.Halls.Count.ShouldBe(2);

        var members = (await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers(null))).Value;
        members.Count.ShouldBe(6);

        // Понеділок 09:00: ранкова йога о 08:00 уже минула, тож сьогодні лишаються два заняття.
        var today = DateOnly.FromDateTime(SqliteApp.Monday9.Date);
        var monday = (await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(new GetSchedule(today, today))).Value;
        monday.Select(s => s.Title).ShouldBe(["Функціональний тренінг", "Пілатес"]);

        var tuesday = (await app.QueryAsync<GetSchedule, IReadOnlyList<SessionSummaryDto>>(
            new GetSchedule(today.AddDays(1), today.AddDays(1)))).Value;
        var pilates = tuesday.Single(s => s.Title == "Пілатес");
        pilates.Occupied.ShouldBe(4);
        pilates.Waitlisted.ShouldBe(2);
    }

    [Fact]
    public async Task Seeding_twice_changes_nothing()
    {
        await using var app = await SqliteApp.StartAsync();
        var seeder = new DemoStudioSeeder(new ScopedSender(app.ScopeFactory), app.Clock);

        await seeder.SeedIfEmptyAsync();
        await seeder.SeedIfEmptyAsync();

        var members = (await app.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(new SearchMembers(null))).Value;
        members.Count.ShouldBe(6);
    }
}
