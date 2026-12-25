namespace Todo.Core;

/// <summary>Справа. Priority з'явився у версії 2.0.</summary>
public sealed record TodoItem(
    int Id, string Title, DateOnly? Due = null, bool Done = false, Priority Priority = Priority.Normal);

public enum Priority { Normal, High }
