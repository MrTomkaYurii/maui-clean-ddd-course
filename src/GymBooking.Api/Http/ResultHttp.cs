using GymBooking.Domain.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace GymBooking.Api.Http;

/// <summary>Єдине місце, де відповідь сценарію стає відповіддю HTTP.</summary>
public static class ResultHttp
{
    public static ProblemHttpResult ToProblem(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        var status = StatusOf(error);
        return TypedResults.Problem(
            detail: error.Message,
            statusCode: status,
            title: TitleOf(status),
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

    /// <summary>Команда без значення: 204, якщо вдалося.</summary>
    public static Results<NoContent, ProblemHttpResult> ToHttp(this Result result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error.ToProblem();
    }

    /// <summary>Запит: 200 і дані, якщо вдалося.</summary>
    public static Results<Ok<T>, ProblemHttpResult> ToHttp<T>(this Result<T> result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error.ToProblem();
    }

    private static int StatusOf(Error error) => error.Code switch
    {
        "Validation" => StatusCodes.Status400BadRequest,
        _ when error.Code.EndsWith("NotFound", StringComparison.Ordinal)
            => StatusCodes.Status404NotFound,
        _ => StatusCodes.Status422UnprocessableEntity,
    };

    private static string TitleOf(int status) => status switch
    {
        StatusCodes.Status400BadRequest => "Запит заповнено неправильно",
        StatusCodes.Status404NotFound => "Не знайдено",
        _ => "Правило студії не дозволяє",
    };
}
