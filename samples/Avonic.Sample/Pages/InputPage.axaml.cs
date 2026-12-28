using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avonic.Components.Controls;

namespace Avonic.Sample.Pages;

[SamplePage("ion-input", Order = 24)]
public partial class InputPage : UserControl
{
    public InputPage()
    {
        InitializeComponent();
        Bound.DataContext = new SignUp();
    }

    /// <summary>Ionic's validation example: the app marks it valid or invalid on change, and touched on blur.</summary>
    private void OnValidatedChange(object? sender, InputChangeEventArgs e)
    {
        var valid = Regex.IsMatch(e.Value ?? "", @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        Validated.Classes.Set(AvonicInput.ValidClass, valid);
        Validated.Classes.Set(AvonicInput.InvalidClass, !valid);
    }

    private void OnValidatedBlur(object? sender, RoutedEventArgs e) => Validated.Classes.Add(AvonicInput.TouchedClass);

    private void OnDebouncedInput(object? sender, InputInputEventArgs e) => DebouncedText.Text = $"ionInput: {e.Value}";
}

/// <summary>A view model that rejects a value by throwing, which the input bound to it shows.</summary>
public sealed class SignUp
{
    /// <summary>The user name: empty until it's typed, then 3 characters or more.</summary>
    public string UserName
    {
        get;
        set => field = value.Length is 1 or 2 ? throw new ArgumentException("Too short: 3 characters or more") : value;
    } = "";
}
