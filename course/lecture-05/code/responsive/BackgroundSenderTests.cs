using GymBooking.Application.Abstractions.Messaging;
using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;
using GymBooking.Screens.Lab.Step4;

namespace GymBooking.Responsive;

public class BackgroundSenderTests
{
    [Fact]
    public async Task Query_leaves_the_screen_thread_and_the_answer_comes_back_to_it()
    {
        using var screen = new ScreenThread();
        var probe = new ProbeSender();
        ISender sender = new BackgroundSender(probe);
        var continuedOn = 0;

        await screen.RunAsync(async () =>
        {
            (await sender.QueryAsync<Ask, int>(new Ask())).Value.ShouldBe(42);
            continuedOn = Environment.CurrentManagedThreadId;
        });

        probe.WorkedOn.ShouldNotBe(screen.Id);
        continuedOn.ShouldBe(screen.Id);
    }

    public sealed record Ask : IQuery<int>;

    /// <summary>Запам'ятовує, на якому потоці його покликали.</summary>
    private sealed class ProbeSender : ISender
    {
        public int WorkedOn { get; private set; }

        public Task<Result> SendAsync<TCommand>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand => throw new NotSupportedException();

        public Task<Result<TResult>> SendAsync<TCommand, TResult>(TCommand command, CancellationToken cancellationToken = default)
            where TCommand : ICommand<TResult> => throw new NotSupportedException();

        public Task<Result<TResult>> QueryAsync<TQuery, TResult>(TQuery query, CancellationToken cancellationToken = default)
            where TQuery : IQuery<TResult>
        {
            WorkedOn = Environment.CurrentManagedThreadId;
            return Task.FromResult((Result<TResult>)(object)Result.Success(42));
        }
    }
}
