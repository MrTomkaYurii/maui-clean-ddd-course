using CommunityToolkit.Mvvm.Messaging;
using GymBooking.Presentation.Services;
using GymBooking.Presentation.ViewModels.Members;
using GymBooking.Presentation.ViewModels.Schedule;
using GymBooking.Presentation.ViewModels.Startup;
using GymBooking.Presentation.ViewModels.Studio;
using Microsoft.Extensions.DependencyInjection;

namespace GymBooking.Presentation;

/// <summary>
/// Реєстрація ViewModels і сервісів презентаційного шару. Порти інтерфейсу (діалоги, навігація,
/// підготовка застосунку, журнал помилок) реєструє проєкт MAUI: лише він знає, як вони виглядають.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<ISender, ScopedSender>();
        services.AddTransient<DemoStudioSeeder>();
        services.AddSingleton<IMessenger>(WeakReferenceMessenger.Default);
        services.AddSingleton<IStudioAccount, LocalAccount>();

        // ViewModels тимчасові: кожен відкритий екран отримує свою, і стан попереднього відвідування
        // не просочується в наступне. Те саме стосується сторінок у MauiProgram.
        services.AddTransient<StartupViewModel>();
        services.AddTransient<SignInViewModel>();
        services.AddTransient<ScheduleViewModel>();
        services.AddTransient<SessionDetailsViewModel>();
        services.AddTransient<NewSessionViewModel>();
        services.AddTransient<MembersViewModel>();
        services.AddTransient<MemberPickerViewModel>();
        services.AddTransient<MemberDetailsViewModel>();
        services.AddTransient<RegisterMemberViewModel>();
        services.AddTransient<PurchaseMembershipViewModel>();
        services.AddTransient<FreezeMembershipViewModel>();
        services.AddTransient<StudioViewModel>();
        services.AddTransient<NewTrainerViewModel>();
        services.AddTransient<NewHallViewModel>();
        return services;
    }
}
