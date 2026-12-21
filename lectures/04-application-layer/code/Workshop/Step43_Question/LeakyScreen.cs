namespace GymBooking.Workshop.Step43_Question;

/// <summary>НЕ РОБІТЬ ТАК. Екран отримав агрегат і може змінити його повз сценарій.</summary>
public sealed class LeakyScreen(ClassSession session, TimeProvider time)
{
    public string Title => session.Title.Value;

    // «Швидкий запис» просто з рядка списку: без абонемента і без збереження.
    public void QuickBook(Guid memberId) => session.Book(new MemberId(memberId), time.GetUtcNow());
}
