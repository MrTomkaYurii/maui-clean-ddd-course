namespace GymBooking.Domain.Scheduling;

/// <summary>Стан запису. Перехід можливий лише з <see cref="Active"/> в один з інших станів.</summary>
public enum BookingStatus
{
    /// <summary>Місце зарезервовано, заняття ще не відбулося або відмітка ще не зроблена.</summary>
    Active,

    /// <summary>Клієнт скасував запис за 2 години до початку або раніше.</summary>
    Cancelled,

    /// <summary>Клієнт скасував пізніше ніж за 2 години до початку (BR-04): візит списується.</summary>
    CancelledLate,

    /// <summary>Студія скасувала заняття (BR-11): візит не списується.</summary>
    CancelledBySession,

    /// <summary>Клієнт прийшов на заняття.</summary>
    Attended,

    /// <summary>Клієнт не прийшов і не скасував: візит списується.</summary>
    NoShow,
}
