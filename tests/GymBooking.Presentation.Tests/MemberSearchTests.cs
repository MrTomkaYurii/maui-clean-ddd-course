using GymBooking.Application.Membership.SearchMembers;
using GymBooking.Presentation.Formatting;
using GymBooking.Presentation.Tests.Fakes;
using GymBooking.Presentation.ViewModels;
using GymBooking.Presentation.ViewModels.Members;

namespace GymBooking.Presentation.Tests;

public sealed class MemberSearchTests
{
    [Fact]
    public async Task Typing_searches_only_after_the_last_letter()
    {
        var ui = new Ui();
        ui.Sender.On<SearchMembers, IReadOnlyList<MemberSummaryDto>>(q => Result.Success<IReadOnlyList<MemberSummaryDto>>(
            [new MemberSummaryDto(Guid.NewGuid(), "Олена Шевчук", "+380501112233")]));
        var vm = new MembersViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors) { SearchDelay = TimeSpan.FromMilliseconds(50) };

        vm.SearchText = "О";
        vm.SearchText = "Ол";
        vm.SearchText = "Оле";
        await Task.Delay(300);

        ui.Sender.SentOf<SearchMembers>().ShouldHaveSingleItem().Term.ShouldBe("Оле");
        vm.Members.ShouldHaveSingleItem().Phone.ShouldBe("+380 50 111 22 33");
        vm.State.ShouldBe(PageState.Content);
    }

    [Fact]
    public async Task Nothing_found_says_what_was_searched()
    {
        var ui = new Ui();
        ui.Sender.On<SearchMembers, IReadOnlyList<MemberSummaryDto>>(_ => Result.Success<IReadOnlyList<MemberSummaryDto>>([]));
        var vm = new MembersViewModel(ui.Sender, ui.Navigator, ui.Dialogs, ui.Errors) { SearchDelay = TimeSpan.Zero };

        vm.SearchText = "Зенон ";
        await Task.Delay(50);

        vm.State.ShouldBe(PageState.Empty);
        vm.EmptyMessage.ShouldBe("Нікого не знайдено за запитом «Зенон».");
    }
}

public sealed class FormattingTests
{
    [Theory]
    [InlineData(1, "1 місце")]
    [InlineData(3, "3 місця")]
    [InlineData(5, "5 місць")]
    [InlineData(11, "11 місць")]
    [InlineData(21, "21 місце")]
    [InlineData(22, "22 місця")]
    [InlineData(0, "0 місць")]
    public void Ukrainian_plural_follows_the_last_digits(int count, string expected) =>
        StudioFormat.Plural(count, "місце", "місця", "місць").ShouldBe(expected);

    [Fact]
    public void Phone_is_grouped_for_reading() => PhoneFormat.Pretty("+380671234567").ShouldBe("+380 67 123 45 67");
}
