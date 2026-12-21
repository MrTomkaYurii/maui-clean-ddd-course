using GymBooking.Application.Abstractions.Validation;
using GymBooking.Application.Membership.SearchMembers;

namespace GymBooking.Application.Tests.Membership;

public sealed class SearchMembersTests
{
    [Fact]
    public async Task Empty_term_lists_members_alphabetically_up_to_the_limit()
    {
        using var app = new TestApp();
        app.AddMember("Олена Шевчук", "+380501112233");
        app.AddMember("Андрій Бондар", "+380671112233");
        app.AddMember("Марта Бойко", "+380931112233");

        var result = await app.Dispatcher.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(
            new SearchMembers(null, Limit: 2));

        result.ShouldSucceed();
        result.Value.Select(m => m.Name).ShouldBe(["Андрій Бондар", "Марта Бойко"]);
    }

    [Fact]
    public async Task Name_is_found_regardless_of_letter_case()
    {
        using var app = new TestApp();
        app.AddMember("Олена Шевчук", "+380501112233");
        app.AddMember("Марта Бойко", "+380931112233");

        var result = await app.Dispatcher.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(
            new SearchMembers("олена"));

        result.Value.ShouldHaveSingleItem().Name.ShouldBe("Олена Шевчук");
    }

    [Fact]
    public async Task Phone_is_found_by_digits_typed_with_spaces()
    {
        using var app = new TestApp();
        app.AddMember("Олена Шевчук", "+380501112233");
        app.AddMember("Марта Бойко", "+380931112233");

        var result = await app.Dispatcher.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(
            new SearchMembers("093 111"));

        var member = result.Value.ShouldHaveSingleItem();
        member.Name.ShouldBe("Марта Бойко");
        member.Phone.ShouldBe("+380931112233");
    }

    [Fact]
    public async Task Too_large_limit_is_a_validation_error()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.QueryAsync<SearchMembers, IReadOnlyList<MemberSummaryDto>>(
            new SearchMembers("а", Limit: 1000));

        result.ShouldFailWith(ValidationErrors.Code);
    }
}

public sealed class MemberProfileTests
{
    [Fact]
    public async Task Profile_shows_name_and_normalized_phone()
    {
        using var app = new TestApp();
        var member = app.AddMember("Олена Шевчук", "+380501112233");

        var result = await app.Dispatcher.QueryAsync<GymBooking.Application.Membership.GetMemberProfile.GetMemberProfile,
            GymBooking.Application.Membership.GetMemberProfile.MemberProfileDto>(new(member.Id.Value));

        result.ShouldSucceed();
        result.Value.Name.ShouldBe("Олена Шевчук");
        result.Value.Phone.ShouldBe("+380501112233");
    }

    [Fact]
    public async Task Unknown_member_is_reported()
    {
        using var app = new TestApp();

        var result = await app.Dispatcher.QueryAsync<GymBooking.Application.Membership.GetMemberProfile.GetMemberProfile,
            GymBooking.Application.Membership.GetMemberProfile.MemberProfileDto>(new(Guid.NewGuid()));

        result.ShouldFailWith("Membership.MemberNotFound");
    }
}
