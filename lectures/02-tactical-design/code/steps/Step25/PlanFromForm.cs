using GymBooking.Domain.Scheduling;

namespace GymBooking.Steps.Step25;

/// <summary>Те, що ввів адміністратор: самі рядки й числа, ще нічого не гарантовано.</summary>
public sealed record SessionForm(string? Title, int Capacity, DateTimeOffset Start, int Minutes);

public static class PlanFromForm
{
    public static Result<ClassSession> Plan(SessionForm form, Trainer trainer, Hall hall, DateTimeOffset now)
    {
        var title = SessionTitle.Create(form.Title);
        if (title.IsFailure)
        {
            return title.Error;
        }

        var capacity = Capacity.Create(form.Capacity);
        if (capacity.IsFailure)
        {
            return capacity.Error;
        }

        var slot = TimeSlot.Create(form.Start, TimeSpan.FromMinutes(form.Minutes));
        if (slot.IsFailure)
        {
            return slot.Error;
        }

        return ClassSession.Schedule(title.Value, trainer, hall, slot.Value, capacity.Value, now);
    }
}
