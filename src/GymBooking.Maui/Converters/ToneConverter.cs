using System.Globalization;
using GymBooking.Application.Membership.GetMemberMemberships;
using GymBooking.Application.Scheduling.GetSessionDetails;
using GymBooking.Presentation.ViewModels.Schedule;

namespace GymBooking.Maui.Converters;

/// <summary>
/// Перетворює статус з ViewModel на стиль плашки (лекція 4, розділ 4.16).
/// ViewModel каже «заняття повне» мовою предметної області; як це виглядає — справа UI-шару.
/// Параметр конвертера — префікс стилю: <c>Pill</c> для тла, <c>PillText</c> для тексту.
/// </summary>
/// <example>
/// <code>Style="{Binding Badge, Converter={StaticResource Tone}, ConverterParameter=Pill}"</code>
/// </example>
public sealed class ToneConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var tone = ToneOf(value);
        var key = $"{parameter}.{tone}";
        return Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var style) == true ? style : null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException("Стиль не перетворюється назад у статус.");

    /// <summary>Таблиця «статус → тон». Кожен статус має і колір, і текст, тож колір не єдиний носій змісту.</summary>
    internal static string ToneOf(object? value) => value switch
    {
        SessionBadge.Open => "Success",
        SessionBadge.Full => "Danger",
        SessionBadge.InProgress => "Info",
        SessionBadge.Cancelled => "Neutral",
        SessionBadge.Completed => "Neutral",

        AttendeeStatus.Booked => "Info",
        AttendeeStatus.Attended => "Success",
        AttendeeStatus.NoShow => "Danger",
        AttendeeStatus.CancelledLate => "Warning",
        AttendeeStatus.Cancelled or AttendeeStatus.CancelledByStudio => "Neutral",

        MembershipStatus.Active => "Success",
        MembershipStatus.Upcoming or MembershipStatus.Frozen => "Info",
        MembershipStatus.Exhausted => "Warning",
        MembershipStatus.Expired => "Neutral",

        _ => "Neutral",
    };
}
