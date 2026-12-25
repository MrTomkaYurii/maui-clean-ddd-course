using Android.App;
using Android.Runtime;

namespace GymBooking.Maui;

// Android не пускає застосунок на адреси http://. Для сервера на комп'ютері розробника
// робимо виняток, і лише в Debug: у релізі сервер мусить мати сертифікат (лекція 6, розділ 6.13).
#if DEBUG
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication(IntPtr handle, JniHandleOwnership ownership) : MauiApplication(handle, ownership)
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
