namespace GymBooking.Domain.Tests;

/// <summary>Короткі перевірки для <see cref="Result"/>: тест читається як речення.</summary>
internal static class ResultAssertions
{
    public static void ShouldSucceed(this Result result) =>
        result.IsSuccess.ShouldBeTrue($"Очікували успіх, отримали помилку {result.Error}.");

    public static void ShouldFailWith(this Result result, string code)
    {
        result.IsFailure.ShouldBeTrue("Очікували помилку, але операція вдалася.");
        result.Error.Code.ShouldBe(code);
    }

    public static void ShouldFail(this Result result) =>
        result.IsFailure.ShouldBeTrue("Очікували помилку, але операція вдалася.");
}
