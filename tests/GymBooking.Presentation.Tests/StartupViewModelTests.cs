using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Startup;

namespace GymBooking.Presentation.Tests;

public sealed class StartupViewModelTests
{
    [Fact]
    public async Task Successful_start_opens_the_schedule()
    {
        var ui = new Ui();
        var vm = new StartupViewModel(new Initializer(), ui.Account, ui.Navigator, ui.Dialogs, ui.Errors);

        await vm.StartCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Content);
        ui.Navigator.Visited.ShouldHaveSingleItem().Route.ShouldBe(Routes.Schedule);
    }

    [Fact]
    public async Task Failed_start_explains_the_problem_and_retry_continues_the_start()
    {
        var ui = new Ui();
        var initializer = new Initializer { FailuresLeft = 1 };
        var vm = new StartupViewModel(initializer, ui.Account, ui.Navigator, ui.Dialogs, ui.Errors);

        await vm.StartCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Error);
        vm.ErrorMessage.ShouldContain("вільне місце");
        ui.Errors.Reported.ShouldHaveSingleItem().ShouldBeOfType<IOException>();
        ui.Navigator.Visited.ShouldBeEmpty();

        await vm.RetryCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Content);
        ui.Navigator.Visited.ShouldHaveSingleItem().Route.ShouldBe(Routes.Schedule);
    }

    [Fact]
    public async Task Page_appearing_twice_starts_only_once()
    {
        var ui = new Ui();
        var initializer = new Initializer();
        var vm = new StartupViewModel(initializer, ui.Account, ui.Navigator, ui.Dialogs, ui.Errors);

        await vm.StartCommand.ExecuteAsync(null);
        await vm.StartCommand.ExecuteAsync(null);

        initializer.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task Without_a_valid_sign_in_the_start_leads_to_the_sign_in_page()
    {
        var ui = new Ui { Account = { NeedsSignIn = true } };
        var vm = new StartupViewModel(new Initializer(), ui.Account, ui.Navigator, ui.Dialogs, ui.Errors);

        await vm.StartCommand.ExecuteAsync(null);

        ui.Navigator.Visited.ShouldHaveSingleItem().Route.ShouldBe(Routes.SignIn);
    }

    private sealed class Initializer : IAppInitializer
    {
        public int FailuresLeft { get; set; }

        public int Calls { get; private set; }

        public Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            Calls++;
            if (FailuresLeft > 0)
            {
                FailuresLeft--;
                throw new IOException("Диск заповнено");
            }

            return Task.CompletedTask;
        }
    }
}
