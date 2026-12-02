using Avonic.Starter.Models;

namespace Avonic.Starter.ViewModels;

/// <summary>One task, as the list and its page show it. A change is saved through the list it's in.</summary>
public sealed class TodoViewModel(TodoItem model, Action<TodoViewModel> changed) : ObservableObject
{
    public TodoItem Model { get; } = model;

    public string Title
    {
        get => Model.Title;
        set
        {
            value ??= "";
            if (Model.Title != value)
            {
                Model.Title = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ListTitle));
                changed(this);
            }
        }
    }

    /// <summary>The title as the list shows it: <c>Untitled</c> once it's been emptied on the task's page.</summary>
    public string ListTitle => string.IsNullOrWhiteSpace(Title) ? "Untitled" : Title;

    public string Notes
    {
        get => Model.Notes;
        set
        {
            value ??= "";
            if (Model.Notes != value)
            {
                Model.Notes = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasNotes));
                changed(this);
            }
        }
    }

    public bool HasNotes => !string.IsNullOrWhiteSpace(Model.Notes);

    public bool Done
    {
        get => Model.Done;
        set
        {
            if (Model.Done != value)
            {
                Model.Done = value;
                OnPropertyChanged();
                changed(this);
            }
        }
    }

    public TodoPriority Priority
    {
        get => Model.Priority;
        set
        {
            if (Model.Priority != value)
            {
                Model.Priority = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(PriorityText));
                OnPropertyChanged(nameof(PriorityColor));
                OnPropertyChanged(nameof(PriorityKey));
                changed(this);
            }
        }
    }

    /// <summary>The priority as the select's value: <c>low</c>, <c>normal</c> or <c>high</c>.</summary>
    public string PriorityKey
    {
        get => PriorityToKey(Priority);
        set => Priority = KeyToPriority(value);
    }

    public string PriorityText => Priority.ToString();

    /// <summary>The palette's colour for the priority's badge.</summary>
    public string PriorityColor => Priority switch
    {
        TodoPriority.High => "danger",
        TodoPriority.Low => "medium",
        _ => "primary",
    };

    public string CreatedText => "Added " + Model.Created.ToString("d MMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture);

    public static string PriorityToKey(TodoPriority priority) => priority.ToString().ToLowerInvariant();

    public static TodoPriority KeyToPriority(string? key) =>
        Enum.TryParse<TodoPriority>(key, ignoreCase: true, out var priority) ? priority : TodoPriority.Normal;
}
