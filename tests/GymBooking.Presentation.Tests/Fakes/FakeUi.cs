using GymBooking.Domain.SharedKernel;
using GymBooking.Presentation.Services;

namespace GymBooking.Presentation.Tests.Fakes;

public sealed class FakeDialogs : IDialogService
{
    public List<(string Title, string Message)> Alerts { get; } = [];

    public List<(string Title, string Message)> Confirmations { get; } = [];

    public List<string> Toasts { get; } = [];

    public bool ConfirmAnswer { get; set; } = true;

    public string? PromptAnswer { get; set; }

    public Task AlertAsync(string title, string message)
    {
        Alerts.Add((title, message));
        return Task.CompletedTask;
    }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel = "Скасувати")
    {
        Confirmations.Add((title, message));
        return Task.FromResult(ConfirmAnswer);
    }

    public Task<string?> PromptAsync(string title, string message, string accept, string placeholder, int maxLength) =>
        Task.FromResult(PromptAnswer);

    public Task ToastAsync(string message)
    {
        Toasts.Add(message);
        return Task.CompletedTask;
    }
}

public sealed class FakeNavigator : INavigator
{
    public List<(string Route, IReadOnlyDictionary<string, object>? Parameters)> Visited { get; } = [];

    public int BackCount { get; private set; }

    public Task GoToAsync(string route, IReadOnlyDictionary<string, object>? parameters = null)
    {
        Visited.Add((route, parameters));
        return Task.CompletedTask;
    }

    public Task GoBackAsync()
    {
        BackCount++;
        return Task.CompletedTask;
    }
}

public sealed class FakeErrorReporter : IErrorReporter
{
    public List<Exception> Reported { get; } = [];

    public void Report(Exception exception, string operation) => Reported.Add(exception);
}

/// <summary>Годинник студії з київськими правилами переходу на літній час.</summary>
public sealed class StudioClock(DateTimeOffset now) : TimeProvider
{
    public static readonly TimeZoneInfo Kyiv = TimeZoneInfo.CreateCustomTimeZone(
        "Studio/Kyiv", TimeSpan.FromHours(2), "Studio", "Studio", "Studio summer",
        [TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            DateTime.MinValue.Date,
            DateTime.MaxValue.Date,
            TimeSpan.FromHours(1),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 3, 0, 0), 3, 5, DayOfWeek.Sunday),
            TimeZoneInfo.TransitionTime.CreateFloatingDateRule(new DateTime(1, 1, 1, 4, 0, 0), 10, 5, DayOfWeek.Sunday))]);

    /// <summary>Понеділок, 1 лютого 2027 року, 09:00 за часом студії.</summary>
    public static readonly DateTimeOffset Monday9 = new(2027, 2, 1, 9, 0, 0, TimeSpan.FromHours(2));

    public override TimeZoneInfo LocalTimeZone => Kyiv;

    public override DateTimeOffset GetUtcNow() => now.ToUniversalTime();
}

public sealed class FakeAccount : IStudioAccount
{
    public bool NeedsSignIn { get; set; }

    public string? DisplayName { get; set; }

    public Result Answer { get; set; } = Result.Success();

    public List<string> Logins { get; } = [];

    public Task<Result> SignInAsync(string login, string password, CancellationToken cancellationToken = default)
    {
        Logins.Add(login);
        return Task.FromResult(Answer);
    }

    public Task SignOutAsync()
    {
        NeedsSignIn = true;
        return Task.CompletedTask;
    }
}

/// <summary>Усе, що потрібно ViewModel, в одному місці.</summary>
public sealed class Ui
{
    public FakeSender Sender { get; } = new();

    public FakeDialogs Dialogs { get; } = new();

    public FakeNavigator Navigator { get; } = new();

    public FakeErrorReporter Errors { get; } = new();

    public FakeAccount Account { get; } = new();

    public TimeProvider Clock { get; init; } = new StudioClock(StudioClock.Monday9);
}

public sealed class FakeAppVersion : IAppVersion
{
    public string DisplayVersion { get; init; } = "1.0";

    public string Build { get; init; } = "1";
}

public sealed class FakeDiagnostics : IDiagnostics
{
    public bool HasLog { get; set; } = true;

    public Exception? Failure { get; set; }

    public int Shared { get; private set; }

    public Task<bool> ShareLogAsync()
    {
        if (Failure is not null)
        {
            return Task.FromException<bool>(Failure);
        }

        Shared++;
        return Task.FromResult(HasLog);
    }
}

public sealed class FakeTheme : IThemeService
{
    public ThemeChoice Current { get; set; } = ThemeChoice.System;

    public void Apply(ThemeChoice choice) => Current = choice;
}
