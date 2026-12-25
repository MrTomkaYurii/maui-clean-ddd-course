using GymBooking.Application.Scheduling.AddHall;
using GymBooking.Application.Scheduling.AddTrainer;
using GymBooking.Application.Scheduling.DeactivateTrainer;
using GymBooking.Application.Scheduling.GetStudio;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Domain.Scheduling;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Schedule;
using GymBooking.Presentation.ViewModels.Studio;

namespace GymBooking.Presentation.Tests;

/// <summary>Вкладка «Студія» і її форми (лекція 7, розділ 7.8).</summary>
public sealed class StudioViewModelTests
{
    private static readonly StudioTrainerDto Olena = new(Guid.NewGuid(), "Олена Коваль", IsActive: true);
    private static readonly StudioTrainerDto Taras = new(Guid.NewGuid(), "Тарас Гнатюк", IsActive: false);
    private static readonly HallOptionDto BigHall = new(Guid.NewGuid(), "Великий зал", 21);

    private static StudioViewModel Create(Ui ui, FakeDiagnostics? diagnostics = null, FakeTheme? theme = null) =>
        new(ui.Sender, ui.Navigator, ui.Account, new FakeAppVersion { DisplayVersion = "1.1", Build = "2" },
            theme ?? new FakeTheme(), diagnostics ?? new FakeDiagnostics(), ui.Dialogs, ui.Errors);

    [Fact]
    public void Chosen_theme_is_applied_at_once()
    {
        var theme = new FakeTheme { Current = ThemeChoice.Dark };
        var vm = Create(new Ui(), theme: theme);
        vm.SelectedTheme.Name.ShouldBe("Темна");

        vm.SelectedTheme = vm.Themes.Single(t => t.Choice == ThemeChoice.Light);

        theme.Current.ShouldBe(ThemeChoice.Light);
    }

    [Fact]
    public async Task Empty_studio_tells_what_is_missing_before_sessions_can_be_planned()
    {
        var ui = new Ui();
        ui.Sender.On<GetStudio, StudioDto>(_ => new StudioDto([], []));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Content);
        vm.SetupHint.ShouldBe("Щоб планувати заняття, додайте хоча б одного тренера і один зал.");
    }

    [Fact]
    public async Task Former_trainer_alone_does_not_count_as_ready()
    {
        var ui = new Ui();
        ui.Sender.On<GetStudio, StudioDto>(_ => new StudioDto([Taras], [BigHall]));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.SetupHint.ShouldBe("Щоб планувати заняття, додайте хоча б одного тренера, який працює в студії.");
        vm.Trainers.Single().AccessibleDescription.ShouldBe("Тарас Гнатюк, більше не працює");
        vm.Halls.Single().CapacityText.ShouldBe("до 21 людини");
    }

    [Fact]
    public async Task Ready_studio_shows_no_hint_and_the_installed_version()
    {
        var ui = new Ui();
        ui.Sender.On<GetStudio, StudioDto>(_ => new StudioDto([Olena], [BigHall]));
        var vm = Create(ui);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.HasSetupHint.ShouldBeFalse();
        vm.VersionText.ShouldBe("Версія 1.1, збірка 2");
    }

    [Fact]
    public async Task Deactivation_asks_first_and_reloads_the_list()
    {
        var ui = new Ui();
        var loads = 0;
        ui.Sender.On<GetStudio, StudioDto>(_ =>
        {
            loads++;
            return loads == 1 ? new StudioDto([Olena], [BigHall]) : new StudioDto([Olena with { IsActive = false }], [BigHall]);
        });
        ui.Sender.On<DeactivateTrainer>(_ => Result.Success());
        var vm = Create(ui);
        await vm.AppearingCommand.ExecuteAsync(null);

        await vm.DeactivateTrainerCommand.ExecuteAsync(vm.Trainers[0]);

        ui.Dialogs.Confirmations.Single().Message.ShouldContain("Олена Коваль");
        ui.Sender.SentOf<DeactivateTrainer>().Single().TrainerId.ShouldBe(Olena.Id);
        vm.Trainers.Single().StatusText.ShouldBe("Більше не працює");
    }

    [Fact]
    public async Task Declined_confirmation_changes_nothing()
    {
        var ui = new Ui();
        ui.Dialogs.ConfirmAnswer = false;
        ui.Sender.On<GetStudio, StudioDto>(_ => new StudioDto([Olena], [BigHall]));
        var vm = Create(ui);
        await vm.AppearingCommand.ExecuteAsync(null);

        await vm.DeactivateTrainerCommand.ExecuteAsync(vm.Trainers[0]);

        ui.Sender.SentOf<DeactivateTrainer>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Empty_log_is_reported_instead_of_opening_an_empty_share_sheet()
    {
        var ui = new Ui();
        var vm = Create(ui, new FakeDiagnostics { HasLog = false });

        await vm.ShareLogCommand.ExecuteAsync(null);

        ui.Dialogs.Toasts.ShouldBe(["Журнал порожній: помилок не було"]);
    }

    [Fact]
    public async Task Failed_share_is_explained_and_reported()
    {
        var ui = new Ui();
        var vm = Create(ui, new FakeDiagnostics { Failure = new IOException("disk") });

        await vm.ShareLogCommand.ExecuteAsync(null);

        ui.Errors.Reported.Single().ShouldBeOfType<IOException>();
        ui.Dialogs.Alerts.Single().Title.ShouldBe("Не вдалося поділитися журналом");
    }

    [Fact]
    public async Task Taken_hall_name_appears_under_the_name_field()
    {
        var ui = new Ui();
        ui.Sender.On<AddHall, HallId>(_ => new Error("Scheduling.HallNameTaken", "Зал з такою назвою вже є."));
        var vm = new NewHallViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors) { Name = "Великий зал" };

        await vm.SaveCommand.ExecuteAsync(null);

        vm.NameError.ShouldBe("Зал з такою назвою вже є.");
        vm.CapacityError.ShouldBeNull();
        ui.Navigator.BackCount.ShouldBe(0);
    }

    [Fact]
    public async Task Saved_trainer_closes_the_form()
    {
        var ui = new Ui();
        ui.Sender.On<AddTrainer, TrainerId>(_ => TrainerId.New());
        var vm = new NewTrainerViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors) { Name = "  Ірина Мороз " };

        await vm.SaveCommand.ExecuteAsync(null);

        ui.Dialogs.Toasts.ShouldBe(["Тренера Ірина Мороз додано"]);
        ui.Navigator.BackCount.ShouldBe(1);
    }

    [Fact]
    public async Task New_session_form_without_trainers_leads_to_the_studio_tab()
    {
        var ui = new Ui();
        ui.Sender.On<GetStudioResources, StudioResourcesDto>(_ => new StudioResourcesDto([], []));
        var vm = new NewSessionViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        await vm.AppearingCommand.ExecuteAsync(null);

        await vm.OpenStudioCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Empty);
        ui.Navigator.Visited.Single().Route.ShouldBe(Routes.Studio);
    }
}
