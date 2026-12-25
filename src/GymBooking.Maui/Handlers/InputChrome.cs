using Microsoft.Maui.Handlers;

namespace GymBooking.Maui.Handlers;

/// <summary>
/// Налаштування платформних елементів через mapper обробника (лекція 4, розділ 4.12).
/// На Android поля вводу малюють власне підкреслення. У GymBooking кожне поле вже стоїть у рамці
/// <see cref="Controls.FormField"/>, тож підкреслення дало б подвійну межу, а в стані помилки —
/// дві різні лінії різного кольору. Тут його прибрано для чотирьох типів полів.
/// На Windows список показує <c>Title</c> другим підписом над собою, а поле часу не вужчає менш як на 242
/// одиниці й обрізає хвилини в половині рядка. Обидві звички вимкнено: підпис уже є у FormField.
/// </summary>
internal static class InputChrome
{
    private const string Key = "GymBooking.FlatInput";

    public static MauiAppBuilder UseFlatInputs(this MauiAppBuilder builder)
    {
        EntryHandler.Mapper.AppendToMapping(Key, (handler, _) => RemoveUnderline(handler.PlatformView));
#if WINDOWS
        PickerHandler.Mapper.AppendToMapping(Key + ".Title", (handler, picker) =>
        {
            handler.PlatformView.PlaceholderText = picker.Title;
            handler.PlatformView.Loaded += (sender, _) =>
            {
                var list = (Microsoft.UI.Xaml.Controls.ComboBox)sender;
                list.Header = null;
                list.HeaderTemplate = null;
            };
        });
        TimePickerHandler.Mapper.AppendToMapping(Key + ".Width", (handler, _) =>
            handler.PlatformView.Loaded += (sender, _) => LetShrink((Microsoft.UI.Xaml.DependencyObject)sender));
#endif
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

#if WINDOWS
    // Найменшу ширину задано всередині шаблону WinUI, на кнопці, тож шукаємо її у візуальному дереві.
    private static void LetShrink(Microsoft.UI.Xaml.DependencyObject parent)
    {
        for (var i = 0; i < Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = Microsoft.UI.Xaml.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is Microsoft.UI.Xaml.Controls.Button button)
            {
                button.MinWidth = 120;
                button.MinHeight = 46;
                ((Microsoft.UI.Xaml.FrameworkElement)button.Content).VerticalAlignment = Microsoft.UI.Xaml.VerticalAlignment.Center;
                return;
            }

            LetShrink(child);
        }
    }
#endif
}
