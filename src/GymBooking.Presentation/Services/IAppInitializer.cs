namespace GymBooking.Presentation.Services;

/// <summary>
/// Підготовка застосунку до роботи: база, міграції, недоставлені події. Реалізацію дає
/// проєкт MAUI, бо лише він знає про інфраструктуру (лекція 2, розділ 2.14).
/// </summary>
public interface IAppInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Куди повідомити про несподіваний виняток. ViewModel показує людині зрозуміле повідомлення,
/// а технічні подробиці передає сюди; у MAUI це журнал (лекція 7, розділ 7.8).
/// </summary>
public interface IErrorReporter
{
    void Report(Exception exception, string operation);
}
