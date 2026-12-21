namespace GymBooking.Maui;

// Повне ім'я базового класу потрібне, бо «Application» тут означає ще й простір імен GymBooking.Application.
public class App(SchedulePage page) : Microsoft.Maui.Controls.Application
{
    protected override Window CreateWindow(IActivationState? activationState) => new(page);
}
