namespace GymBooking.Screens.Lab.Step3;

public enum PageState { Loading, Content, Empty, Error }

/// <summary>Стан екрана одним значенням: попереднє зникає саме.</summary>
public sealed class OneState
{
    public PageState State { get; private set; } = PageState.Loading;

    public void Start() => State = PageState.Loading;

    public void Failed() => State = PageState.Error;

    public void Loaded(int count) => State = count == 0 ? PageState.Empty : PageState.Content;

    public string Shows() => State switch
    {
        PageState.Loading => "індикатор",
        PageState.Content => "список",
        PageState.Empty => "пояснення і кнопка дії",
        PageState.Error => "причина і кнопка повтору",
        _ => throw new InvalidOperationException($"Невідомий стан: {State}."),
    };
}
