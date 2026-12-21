namespace GymBooking.Screens.Lab.Step3;

/// <summary>Стан екрана трьома прапорцями: кожен метод мусить пам'ятати про всі три.</summary>
public sealed class ThreeFlags
{
    public bool IsLoading { get; private set; }

    public bool IsEmpty { get; private set; }

    public bool HasError { get; private set; }

    public void Start() => IsLoading = true;               // забули зняти HasError

    public void Failed()
    {
        IsLoading = false;
        HasError = true;
    }

    public void Loaded(int count)
    {
        IsLoading = false;
        IsEmpty = count == 0;                              // і тут забули
    }
}
