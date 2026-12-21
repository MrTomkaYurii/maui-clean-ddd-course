using Microsoft.Maui.Handlers;

namespace GymBooking.Maui.Handlers;

/// <summary>
/// Налаштування платформних елементів через mapper обробника (лекція 6, розділ 2.1).
/// На Android поля вводу малюють власне підкреслення. У GymBooking кожне поле вже стоїть у рамці
/// <see cref="Controls.FormField"/>, тож підкреслення дало б подвійну межу, а в стані помилки —
/// дві різні лінії різного кольору. Тут його прибрано для чотирьох типів полів.
/// </summary>
internal static class InputChrome
{
    private const string Key = "GymBooking.FlatInput";

    public static MauiAppBuilder UseFlatInputs(this MauiAppBuilder builder)
    {
        EntryHandler.Mapper.AppendToMapping(Key, (handler, _) => RemoveUnderline(handler.PlatformView));
        PickerHandler.Mapper.AppendToMapping(Key, (handler, _) => RemoveUnderline(handler.PlatformView));
        DatePickerHandler.Mapper.AppendToMapping(Key, (handler, _) => RemoveUnderline(handler.PlatformView));
        TimePickerHandler.Mapper.AppendToMapping(Key, (handler, _) => RemoveUnderline(handler.PlatformView));
        return builder;
    }

    private static void RemoveUnderline(object platformView)
    {
#if ANDROID
        if (platformView is global::Android.Views.View view)
        {
            view.BackgroundTintList = global::Android.Content.Res.ColorStateList.ValueOf(global::Android.Graphics.Color.Transparent);
        }
#endif
    }
}
