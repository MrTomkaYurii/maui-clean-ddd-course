namespace GymBooking.Screens.Lab.Step1;

/// <summary>Картка заняття, яка вміє змінитися, але нікому про це не каже.</summary>
public sealed class SilentCard
{
    public int Free { get; private set; } = 1;

    public string FreeText => $"Вільно: {Free}";

    public void Book() => Free--;
}
