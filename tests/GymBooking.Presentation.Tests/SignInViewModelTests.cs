using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels.Startup;

namespace GymBooking.Presentation.Tests;

public sealed class SignInViewModelTests
{
    private readonly Ui _ui = new();

    private SignInViewModel Create() => new(_ui.Account, _ui.Navigator, _ui.Dialogs, _ui.Errors);

    [Fact]
    public async Task Successful_sign_in_opens_the_schedule_and_forgets_the_password()
    {
        var vm = Create();
        (vm.Login, vm.Password) = (" marina ", "a-password");

        await vm.SignInCommand.ExecuteAsync(null);

        _ui.Account.Logins.ShouldBe(["marina"]);
        vm.Password.ShouldBeEmpty();
        _ui.Navigator.Visited.ShouldHaveSingleItem().Route.ShouldBe(Routes.Schedule);
    }

    [Fact]
    public async Task Refusal_stays_next_to_the_form_until_the_password_is_edited()
    {
        _ui.Account.Answer = new Error("Auth.Wrong", "Логін або пароль неправильні.");
        var vm = Create();
        (vm.Login, vm.Password) = ("marina", "wrong");

        await vm.SignInCommand.ExecuteAsync(null);
        vm.FormError.ShouldBe("Логін або пароль неправильні.");
        _ui.Navigator.Visited.ShouldBeEmpty();

        vm.Password = "another";
        vm.FormError.ShouldBeNull();
    }

    [Fact]
    public async Task Empty_form_does_not_disturb_the_server()
    {
        var vm = Create();

        await vm.SignInCommand.ExecuteAsync(null);

        vm.FormError.ShouldBe("Введіть логін і пароль.");
        _ui.Account.Logins.ShouldBeEmpty();
    }
}
