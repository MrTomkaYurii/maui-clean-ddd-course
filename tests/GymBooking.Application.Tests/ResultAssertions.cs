namespace GymBooking.Application.Tests;

internal static class ResultAssertions
{
    public static void ShouldSucceed(this Result result) =>
        result.IsSuccess.ShouldBeTrue($"Очікували успіх, отримали помилку {result.Error}.");

    public static void ShouldFailWith(this Result result, string code)
    {
        result.IsFailure.ShouldBeTrue("Очікували помилку, але операція вдалася.");
        result.Error.Code.ShouldBe(code);
    }
}
