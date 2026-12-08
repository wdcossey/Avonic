namespace Avonic.Starter.Models;

/// <summary>How urgent a task is.</summary>
public enum TodoPriority
{
    Low,
    Normal,
    High,
}

/// <summary>A task as it's saved in <c>tasks.json</c>.</summary>
public sealed class TodoItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = "";

    public string Notes { get; set; } = "";

    public TodoPriority Priority { get; set; } = TodoPriority.Normal;

    public bool Done { get; set; }

    public DateTimeOffset Created { get; set; } = DateTimeOffset.Now;

    /// <summary>A copy, to save on another thread while the task goes on changing on this one.</summary>
    public TodoItem Copy() => (TodoItem)MemberwiseClone();
}
