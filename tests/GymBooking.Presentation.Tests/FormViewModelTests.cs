using GymBooking.Application.Membership.FreezeMembership;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Application.Membership.RegisterMember;
using GymBooking.Application.Scheduling.BookSession;
using GymBooking.Application.Scheduling.GetStudioResources;
using GymBooking.Application.Scheduling.ScheduleSession;
using GymBooking.Domain.Membership;
using GymBooking.Domain.Scheduling;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Members;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Presentation.Tests;

public sealed class NewSessionViewModelTests
{
    private static readonly TrainerOptionDto Olena = new(Guid.NewGuid(), "Олена Коваль");
    private static readonly HallOptionDto SmallHall = new(Guid.NewGuid(), "Малий зал", 8);

    private static async Task<NewSessionViewModel> OpenAsync(Ui ui)
    {
        ui.Sender.On<GetStudioResources, StudioResourcesDto>(_ => new StudioResourcesDto([Olena], [SmallHall]));
        var vm = new NewSessionViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        await vm.AppearingCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public async Task Choosing_a_hall_limits_capacity_and_explains_the_limit()
    {
        var vm = await OpenAsync(new Ui());

        vm.SelectedHall = SmallHall;

        vm.Capacity.ShouldBe(8);
        vm.MaxCapacity.ShouldBe(8);
        vm.CapacityHint.ShouldBe("У залі «Малий зал» до 8 місць.");
    }

    [Fact]
    public async Task Unselected_trainer_and_hall_are_marked_without_calling_the_use_case()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui);

        await vm.SaveCommand.ExecuteAsync(null);

        vm.SelectedTrainerError.ShouldBe("Оберіть тренера.");
        vm.SelectedHallError.ShouldBe("Оберіть зал.");
        ui.Sender.SentOf<ScheduleSession>().ShouldBeEmpty();
    }

    [Theory]
    [InlineData("Scheduling.Title", nameof(NewSessionViewModel.SessionTitleError))]
    [InlineData("BR-14", nameof(NewSessionViewModel.CapacityError))]
    [InlineData("Scheduling.StartInPast", nameof(NewSessionViewModel.DateError))]
    [InlineData("BR-06", nameof(NewSessionViewModel.FormError))]
    public async Task Use_case_errors_appear_next_to_their_fields(string code, string property)
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui);
        vm.SelectedTrainer = Olena;
        vm.SelectedHall = SmallHall;
        ui.Sender.On<ScheduleSession, ClassSessionId>(_ => new Error(code, "Повідомлення домену"));

        await vm.SaveCommand.ExecuteAsync(null);

        typeof(NewSessionViewModel).GetProperty(property)!.GetValue(vm).ShouldBe("Повідомлення домену");
        ui.Dialogs.Alerts.ShouldBeEmpty();
        ui.Navigator.BackCount.ShouldBe(0);
    }

    [Fact]
    public async Task Form_time_is_studio_time_and_success_returns_to_the_schedule()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui);
        vm.SessionTitle = "Йога";
        vm.SelectedTrainer = Olena;
        vm.SelectedHall = SmallHall;
        vm.Date = new DateTime(2027, 2, 2);
        vm.Time = new TimeSpan(18, 0, 0);
        ui.Sender.On<ScheduleSession, ClassSessionId>(_ => new ClassSessionId(Guid.NewGuid()));

        await vm.SaveCommand.ExecuteAsync(null);

        var command = ui.Sender.SentOf<ScheduleSession>().ShouldHaveSingleItem();
        command.Start.ShouldBe(new DateTimeOffset(2027, 2, 2, 18, 0, 0, TimeSpan.FromHours(2)));
        command.Duration.ShouldBe(TimeSpan.FromHours(1));
        ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldBe("Заняття заплановано");
        ui.Navigator.BackCount.ShouldBe(1);
    }

    [Fact]
    public async Task Time_skipped_by_the_spring_clock_change_is_rejected_by_the_form()
    {
        var ui = new Ui();
        var vm = await OpenAsync(ui);
        vm.SelectedTrainer = Olena;
        vm.SelectedHall = SmallHall;
        vm.Date = new DateTime(2027, 3, 28);
        vm.Time = new TimeSpan(3, 30, 0);

        await vm.SaveCommand.ExecuteAsync(null);

        vm.DateError.ShouldNotBeNull().ShouldContain("такого часу не існує");
        ui.Sender.SentOf<ScheduleSession>().ShouldBeEmpty();
    }

    [Fact]
    public async Task Studio_without_trainers_shows_the_empty_state()
    {
        var ui = new Ui();
        ui.Sender.On<GetStudioResources, StudioResourcesDto>(_ => new StudioResourcesDto([], [SmallHall]));
        var vm = new NewSessionViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);

        await vm.AppearingCommand.ExecuteAsync(null);

        vm.State.ShouldBe(PageState.Empty);
    }
}

public sealed class MemberFormsTests
{
    [Theory]
    [InlineData(1, 7, "1 візит за 7 днів")]
    [InlineData(8, 30, "8 візитів за 30 днів")]
    [InlineData(null, 31, "Без обмеження візитів, 31 день")]
    public void Plan_description_agrees_numbers_with_words(int? visits, int days, string expected) =>
        new PlanOption("План", visits, days).Description.ShouldBe(expected);

    [Fact]
    public async Task Taken_phone_is_shown_next_to_the_phone_field_and_cleared_when_edited()
    {
        var ui = new Ui();
        ui.Sender.On<RegisterMember, MemberId>(_ => new Error("BR-13", "Клієнт з таким телефоном уже зареєстрований."));
        var vm = new RegisterMemberViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors) { Name = "Олена", Phone = "0501112233" };

        await vm.SaveCommand.ExecuteAsync(null);

        vm.PhoneError.ShouldBe("Клієнт з таким телефоном уже зареєстрований.");
        vm.NameError.ShouldBeNull();

        vm.Phone = "0501112234";
        vm.PhoneError.ShouldBeNull();
    }

    [Fact]
    public async Task Registered_member_opens_in_place_of_the_form()
    {
        var ui = new Ui();
        var id = Guid.NewGuid();
        ui.Sender.On<RegisterMember, MemberId>(_ => new MemberId(id));
        var vm = new RegisterMemberViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors)
        {
            Name = " Олена Шевчук ",
            Phone = "050 111 22 33",
        };

        await vm.SaveCommand.ExecuteAsync(null);

        ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldBe("Клієнта Олена Шевчук зареєстровано");
        var (route, parameters) = ui.Navigator.Visited.ShouldHaveSingleItem();
        route.ShouldBe("../" + Routes.MemberDetails);
        parameters![Routes.MemberIdParameter].ShouldBe(id);
    }

    [Fact]
    public async Task Overlapping_membership_is_shown_above_the_save_button()
    {
        var ui = new Ui();
        ui.Sender.On<PurchaseMembership, MembershipId>(_ =>
            new Error("BR-10", "Новий абонемент перетинається в часі з чинним абонементом клієнта."));
        var vm = new PurchaseMembershipViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        vm.ApplyParameters(new Dictionary<string, object> { [Routes.MemberIdParameter] = Guid.NewGuid() });

        await vm.SaveCommand.ExecuteAsync(null);

        vm.FormError.ShouldNotBeNull().ShouldContain("перетинається");
        ui.Sender.SentOf<PurchaseMembership>().ShouldHaveSingleItem().StartDate.ShouldBe(new DateOnly(2027, 2, 1));
        ui.Navigator.BackCount.ShouldBe(0);
    }

    [Fact]
    public async Task Booking_a_full_session_tells_the_waitlist_position()
    {
        var ui = new Ui();
        ui.Sender.On<BookSession, BookingOutcome>(_ => new BookingOutcome.Waitlisted(2));
        var vm = new MemberPickerViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors);
        vm.ApplyParameters(new Dictionary<string, object> { [Routes.SessionIdParameter] = Guid.NewGuid() });

        await vm.PickCommand.ExecuteAsync(new MemberRowViewModel(new(Guid.NewGuid(), "Марта Бойко", "+380931234567")));

        ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldBe("Місць немає: Марта Бойко у листі очікування, позиція 2");
        ui.Navigator.BackCount.ShouldBe(1);
    }
}

public sealed class FreezeMembershipViewModelTests
{
    private static readonly Guid MembershipId = Guid.NewGuid();

    private static FreezeMembershipViewModel Open(Ui ui)
    {
        var vm = new FreezeMembershipViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        vm.ApplyParameters(new Dictionary<string, object> { [Routes.MembershipIdParameter] = MembershipId });
        return vm;
    }

    [Fact]
    public void Form_offers_a_week_from_today_and_tells_its_length()
    {
        var vm = Open(new Ui());

        vm.FromDate.ShouldBe(new DateTime(2027, 2, 1));
        vm.ToDate.ShouldBe(new DateTime(2027, 2, 7));
        vm.Summary.ShouldStartWith("Пауза 7 днів");
    }

    [Fact]
    public void Summary_follows_the_dates()
    {
        var vm = Open(new Ui());

        vm.ToDate = new DateTime(2027, 2, 1);
        vm.Summary.ShouldStartWith("Пауза 1 день");
        vm.FromDate = new DateTime(2027, 2, 3);
        vm.Summary.ShouldBe("Останній день паузи раніший за перший.");
    }

    [Fact]
    public async Task Saved_freeze_returns_to_the_member_card()
    {
        var ui = new Ui();
        ui.Sender.On<FreezeMembership>(_ => Result.Success());
        var vm = Open(ui);

        await vm.SaveCommand.ExecuteAsync(null);

        ui.Sender.SentOf<FreezeMembership>().ShouldHaveSingleItem()
            .ShouldBe(new FreezeMembership(MembershipId, new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 7)));
        ui.Dialogs.Toasts.ShouldHaveSingleItem().ShouldStartWith("Абонемент заморожено до");
        ui.Navigator.BackCount.ShouldBe(1);
    }

    [Fact]
    public async Task Refusal_stays_on_the_form_until_a_date_changes()
    {
        var ui = new Ui();
        ui.Sender.On<FreezeMembership>(_ => MembershipErrors.FreezeTooLong);
        var vm = Open(ui);

        await vm.SaveCommand.ExecuteAsync(null);

        vm.FormError.ShouldBe(MembershipErrors.FreezeTooLong.Message);
        ui.Navigator.BackCount.ShouldBe(0);
        vm.ToDate = new DateTime(2027, 2, 5);
        vm.FormError.ShouldBeNull();
    }

    [Theory]
    [InlineData(MembershipStatus.Active, false, true)]
    [InlineData(MembershipStatus.Upcoming, false, true)]
    [InlineData(MembershipStatus.Active, true, false)]
    [InlineData(MembershipStatus.Exhausted, false, false)]
    [InlineData(MembershipStatus.Expired, false, false)]
    public void Freeze_button_is_offered_only_where_it_can_work(MembershipStatus status, bool frozenBefore, bool expected)
    {
        DateOnly? frozen = frozenBefore ? new DateOnly(2027, 1, 10) : null;
        var card = new MembershipCardViewModel(new MembershipDto(
            MembershipId, "Стандарт", 8, 5, new DateOnly(2027, 1, 5), new DateOnly(2027, 2, 10), frozen, frozen, status));

        card.CanFreeze.ShouldBe(expected);
    }

    [Theory]
    [InlineData(MembershipStatus.Active, null)]
    [InlineData(MembershipStatus.Frozen, "після паузи")]
    [InlineData(MembershipStatus.Expired, "Оформіть новий")]
    public void Member_card_explains_why_booking_is_impossible(MembershipStatus status, string? expected)
    {
        var ui = new Ui();
        var vm = new MemberDetailsViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors)
        {
            Memberships = [new MembershipCardViewModel(new MembershipDto(
                MembershipId, "Стандарт", 8, 5, new DateOnly(2027, 1, 5), new DateOnly(2027, 2, 10), null, null, status))],
        };

        (vm.MembershipHint ?? string.Empty).ShouldContain(expected ?? string.Empty);
        (vm.MembershipHint is null).ShouldBe(expected is null);
    }
}
