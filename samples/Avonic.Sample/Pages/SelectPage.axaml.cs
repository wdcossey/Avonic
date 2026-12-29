using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avonic.Components.Controls;

namespace Avonic.Sample.Pages;

[SamplePage("ion-select", Order = 45)]
public partial class SelectPage : UserControl
{
    private readonly Delivery _delivery = new();

    public SelectPage()
    {
        InitializeComponent();
        FromData.DataContext = _delivery;

        var selects = new[]
        {
            AlertSelect, SheetSelect, PopoverSelect, ModalSelect, MultipleSelect, MultiplePopoverSelect, DescriptionSelect,
            DisabledSelect, FloatingSelect, StackedSelect, SolidSelect, OutlineSelect, RoundSelect, ErrorSelect,
        };
        foreach (var select in selects)
        {
            if (select.Items.Count == 0)
            {
                select.Items.AddRange(Fruits(withDescriptions: select == DescriptionSelect));
            }
        }

        foreach (var select in selects.Append(TemplateSelect).Append(MemberSelect))
        {
            select.IonChange += (_, e) => Status.Text = $"{select.Name}: {Show(e.Value)}";
            select.IonCancel += (_, _) => Status.Text = $"{select.Name}: cancelled";
        }

        ModalSelect.InterfaceOptions = new Dictionary<string, object?> { ["header"] = "Fruits" };
        ErrorSelect.IonChange += (_, _) => ErrorSelect.Classes.Remove("ion-invalid");
    }

    private void OnAddCountry(object? sender, RoutedEventArgs e) => _delivery.AddCountry();

    private static IEnumerable<AvonicSelectOption> Fruits(bool withDescriptions) =>
    [
        new() { Value = "apple", Content = "Apple", Description = withDescriptions ? "Crisp, red or green" : null },
        new() { Value = "banana", Content = "Banana", Description = withDescriptions ? "Yellow and long" : null },
        new() { Value = "cherry", Content = "Cherry", IsEnabled = false },
        new() { Value = "grape", Content = "Grape", Description = withDescriptions ? "In bunches" : null },
    ];

    private static string Show(object? value) => value switch
    {
        null => "none",
        object?[] values => string.Join(", ", values),
        Country country => country.Name,
        _ => value.ToString() ?? "",
    };
}

/// <summary>A country of <see cref="Delivery"/>'s list.</summary>
public sealed record Country(string Code, string Name, bool ShipsTo = true);

/// <summary>A view model whose countries are the options of two selects.</summary>
public sealed class Delivery
{
    private readonly Queue<Country> _more = new([new("jp", "Japan"), new("ke", "Kenya"), new("nz", "New Zealand")]);

    /// <summary>The countries. The selects follow what's added.</summary>
    public ObservableCollection<Country> Countries { get; } = [new("no", "Norway"), new("pe", "Peru"), new("is", "Iceland", ShipsTo: false)];

    /// <summary>The code of the country chosen, by the template's <c>Value</c>.</summary>
    public string? CountryCode { get; set; } = "pe";

    /// <summary>The country itself, as the select with no template gives it.</summary>
    public Country? ReturnTo { get; set; }

    /// <summary>Adds the next country, until there are no more.</summary>
    public void AddCountry()
    {
        if (_more.TryDequeue(out var country))
        {
            Countries.Add(country);
        }
    }
}
