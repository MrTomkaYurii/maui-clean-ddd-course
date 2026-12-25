using MediatR;

namespace GymBooking.Workshop.Step45_Checks;

/// <summary>Навчальна поведінка конвеєра: пише рядок до і після наступної ланки.</summary>
public sealed class TextLogBehavior<TRequest, TResponse>(Action<string> log) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var name = typeof(TRequest).Name;
        log($"{name}: початок");
        var response = await next(cancellationToken);
        log(response.IsSuccess ? $"{name}: успіх" : $"{name}: відмова {response.Error.Code}");
        return response;
    }
}
