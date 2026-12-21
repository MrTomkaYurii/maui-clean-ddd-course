using CommunityToolkit.Mvvm.Input;

namespace GymBooking.Presentation.ViewModels;

/// <summary>
/// ViewModel, якому треба знати, що сторінка з'явилася на екрані (завантажити або оновити дані).
/// Базова сторінка в MAUI викликає <see cref="AppearingCommand"/> з OnAppearing; сама ViewModel
/// при цьому нічого не знає про сторінки. Генератор CommunityToolkit.Mvvm створює властивість
/// AppearingCommand з методу AppearingAsync, і вона неявно реалізує цей контракт.
/// </summary>
public interface IPageLifecycle
{
    IAsyncRelayCommand AppearingCommand { get; }
}
