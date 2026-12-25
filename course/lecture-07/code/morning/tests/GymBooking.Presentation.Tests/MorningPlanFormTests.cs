using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Membership.PurchaseMembership;
using GymBooking.Domain.Membership;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels.Members;

namespace GymBooking.Presentation.Tests;

/// <summary>Версія 1.1: ранковий план на формі абонемента.</summary>
public sealed class MorningPlanFormTests
{
    [Fact]
    public void Morning_plan_says_in_words_what_it_does_not_cover()
    {
        var morning = new PlanOption("Ранковий", 8, 30, new TimeOnly(12, 0));

        morning.Description.ShouldBe("8 візитів за 30 днів, лише на заняття до 12:00");
    }

    [Fact]
    public void Member_card_reminds_about_the_hour()
    {
        var card = new MembershipCardViewModel(new MembershipDto(
            Guid.NewGuid(), "Ранковий", 8, 7, new DateOnly(2027, 2, 1), new DateOnly(2027, 3, 2),
            null, null, MembershipStatus.Active, new TimeOnly(12, 0)));

        card.Visits.ShouldBe("Залишилось 7 з 8, лише на заняття до 12:00");
        card.AccessibleDescription.ShouldContain("до 12:00");
    }

    [Fact]
    public async Task Selected_morning_plan_is_sent_with_its_hour_limit()
    {
        var ui = new Ui();
        ui.Sender.On<PurchaseMembership, MembershipId>(_ => MembershipId.New());
        var vm = new PurchaseMembershipViewModel(ui.Sender, ui.Navigator, ui.Clock, ui.Dialogs, ui.Errors);
        vm.ApplyParameters(new Dictionary<string, object> { [Routes.MemberIdParameter] = Guid.NewGuid() });
        vm.SelectPlanCommand.Execute(vm.Plans.Single(p => p.Name == "Ранковий"));

        await vm.SaveCommand.ExecuteAsync(null);

        ui.Sender.SentOf<PurchaseMembership>().ShouldHaveSingleItem().StartsBefore.ShouldBe(new TimeOnly(12, 0));
        ui.Navigator.BackCount.ShouldBe(1);
    }
}
