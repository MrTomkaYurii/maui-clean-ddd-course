namespace GymBooking.Domain.Tests.SharedKernel;

/// <summary>Поведінка базових типів спільного ядра, на які спирається вся модель.</summary>
public sealed class ResultTests
{
    private static readonly Error SomeRule = new("BR-99", "Тестове правило.");

    [Fact]
    public void Error_converts_to_failed_result()
    {
        Result<int> result = SomeRule;

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldBe(SomeRule);
    }

    [Fact]
    public void Value_converts_to_successful_result()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBe(Error.None);
    }

    [Fact]
    public void Reading_value_of_failed_result_is_a_programming_error()
    {
        Result<int> result = SomeRule;

        Should.Throw<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Errors_are_compared_by_value()
    {
        new Error("BR-01", "x").ShouldBe(new Error("BR-01", "x"));
    }
}
