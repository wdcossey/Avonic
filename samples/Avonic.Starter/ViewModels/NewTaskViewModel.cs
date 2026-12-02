using Avonic.Starter.Models;

namespace Avonic.Starter.ViewModels;

/// <summary>The new task form's fields, bound both ways to its input, textarea and select.</summary>
public sealed class NewTaskViewModel : ObservableObject
{
    private string _title = "";
    private string _notes = "";
    private string _priority = "normal";
    private bool _touched;

    public string Title
    {
        get => _title;
        set
        {
            if (Set(ref _title, value ?? ""))
            {
                OnPropertyChanged(nameof(IsValid));
                OnPropertyChanged(nameof(IsInvalid));
                OnPropertyChanged(nameof(ShowError));
            }
        }
    }

    public string Notes
    {
        get => _notes;
        set => Set(ref _notes, value ?? "");
    }

    /// <summary>The select's value: <c>low</c>, <c>normal</c> or <c>high</c>.</summary>
    public string Priority
    {
        get => _priority;
        set => Set(ref _priority, value ?? "normal");
    }

    public TodoPriority PriorityValue => TodoViewModel.KeyToPriority(Priority);

    public bool IsValid => !string.IsNullOrWhiteSpace(Title);

    /// <summary>For the input's <c>ion-invalid</c> class: Ionic shows the error text while it's there with <c>ion-touched</c>.</summary>
    public bool IsInvalid => !IsValid;

    /// <summary>For the input's <c>ion-touched</c> class: true once the form has been saved.</summary>
    public bool Touched
    {
        get => _touched;
        private set
        {
            if (Set(ref _touched, value))
            {
                OnPropertyChanged(nameof(ShowError));
            }
        }
    }

    /// <summary>
    /// Whether the title shows its error: once the form has been saved without one, as Ionic shows an input's error text only once
    /// it's <c>ion-touched</c> and <c>ion-invalid</c>.
    /// </summary>
    public bool ShowError => _touched && !IsValid;

    /// <summary>Marks the form touched, for <see cref="ShowError"/>; true if it can be saved.</summary>
    public bool TrySave()
    {
        Touched = true;
        return IsValid;
    }
}
