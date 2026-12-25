using GymBooking.Maui.Views.Members;
using GymBooking.Maui.Views.Schedule;
using GymBooking.Maui.Views.Studio;
using GymBooking.Presentation.Services;

namespace GymBooking.Maui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Маршрути беруться з Presentation.Routes: ViewModel і Shell не можуть розійтися в назвах.
        // Сторінки створює контейнер залежностей, тож кожна отримує свою ViewModel через конструктор.
        Routing.RegisterRoute(Routes.SessionDetails, typeof(SessionDetailsPage));
        Routing.RegisterRoute(Routes.NewSession, typeof(NewSessionPage));
        Routing.RegisterRoute(Routes.MemberPicker, typeof(MemberPickerPage));
        Routing.RegisterRoute(Routes.MemberDetails, typeof(MemberDetailsPage));
        Routing.RegisterRoute(Routes.RegisterMember, typeof(RegisterMemberPage));
        Routing.RegisterRoute(Routes.PurchaseMembership, typeof(PurchaseMembershipPage));
        Routing.RegisterRoute(Routes.FreezeMembership, typeof(FreezeMembershipPage));
        Routing.RegisterRoute(Routes.NewTrainer, typeof(NewTrainerPage));
        Routing.RegisterRoute(Routes.NewHall, typeof(NewHallPage));
    }
}
