using System.Collections;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avonic.Components.Controls;

namespace Avonic.Sample.Pages;

[SamplePage("ion-searchbar", Order = 26)]
public partial class SearchbarPage : UserControl
{
    public SearchbarPage()
    {
        InitializeComponent();
        Bound.DataContext = new PlaceSearch();
    }

    private void Log(string line) => LogText.Text = line + "\n" + LogText.Text;

    private void OnLoggedInput(object? sender, SearchbarInputEventArgs e) => Log($"ionInput: {e.Value}");

    private void OnLoggedChange(object? sender, SearchbarChangeEventArgs e) => Log($"ionChange: {e.Value}");

    private void OnLoggedClear(object? sender, RoutedEventArgs e) => Log("ionClear");

    private void OnLoggedCancel(object? sender, RoutedEventArgs e) => Log("ionCancel");
}

/// <summary>A view model that takes any query and calls one with a <c>#</c> wrong, which the searchbar bound to it shows.</summary>
public sealed class PlaceSearch : INotifyDataErrorInfo
{
    /// <summary>What's searched for: wrong from the start, so that the page shows it.</summary>
    public string? Query
    {
        get;
        set
        {
            field = value;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Query)));
        }
    } = "Zürich#";

    /// <inheritdoc/>
    public bool HasErrors => Query?.Contains('#') is true;

    /// <inheritdoc/>
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <inheritdoc/>
    public IEnumerable GetErrors(string? propertyName) => HasErrors ? new[] { "Letters and digits only" } : [];
}
