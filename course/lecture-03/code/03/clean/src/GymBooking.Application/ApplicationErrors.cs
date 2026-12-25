using GymBooking.Domain.SharedKernel;

namespace GymBooking.Application;

/// <summary>Помилки сценаріїв: те, чого модель знати не може, бо не шукає даних.</summary>
public static class ApplicationErrors
{
    public static readonly Error SessionNotFound =
        new("Application.SessionNotFound", "Цього заняття вже немає в розкладі.");
}
