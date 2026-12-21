using GymBooking.Domain.Scheduling;

namespace GymBooking.Presentation;

/// <summary>Один рядок списку: готовий текст, який лишається тільки показати.</summary>
public sealed record SessionRow(ClassSessionId Id, string Title, string Details);
