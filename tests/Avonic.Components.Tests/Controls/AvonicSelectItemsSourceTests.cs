using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Avonic.Components.Tests.Behaviors;
using Stage = Avonic.Components.Tests.Controls.AvonicPopoverTests.Stage;

namespace Avonic.Components.Tests.Controls;

/// <summary>A city of a view model's list, whose name and state change.</summary>
public sealed class City(int id, string name, bool closed = false) : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public int Id { get; set => Set(ref field, value); } = id;

    public string Name { get; set => Set(ref field, value); } = name;

    public bool Closed { get; set => Set(ref field, value); } = closed;

    public override string ToString() => $"City {Id}";

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

/// <summary>The view model of <see cref="SelectFromData"/>. It counts what's written to it.</summary>
public sealed class CityPage
{
    public ObservableCollection<City> Cities { get; } = [new(1, "Oslo"), new(2, "Lima"), new(3, "Pune", closed: true)];

    public City First => Cities[0];

    public SelectOptionJustify? Justify => SelectOptionJustify.End;

    public int Writes { get; private set; }

    public int? City
    {
        get;
        set
        {
            field = value;
            Writes++;
        }
    } = 2;

    public City? Chosen
    {
        get;
        set
        {
            field = value;
            Writes++;
        }
    }
}

/// <summary>A page whose selects have their options from <see cref="CityPage"/>, compiled.</summary>
public partial class SelectFromData : UserControl
{
    public SelectFromData() => AvaloniaXamlLoader.Load(this);
}

/// <summary>
/// <c>ItemsSource</c>, <c>ItemTemplate</c> and <c>DisplayMemberBinding</c> on <c>ion-select</c> (#389), an extension: the options an
/// Angular or React loop makes in Ionic, so what's asserted of them is what <c>select.js</c> does when its children come, go and
/// change. <c>childOpts</c> is read when the text renders and when an interface opens; <c>value</c> is never set by it.
/// </summary>
public class AvonicSelectItemsSourceTests
{
    private const double Settled = 600;

    /// <summary>The template an app would write: a value, a text and a state, from the item.</summary>
    private static FuncDataTemplate<City> Template(Action? built = null) => new((_, _) =>
    {
        built?.Invoke();
        return new AvonicSelectOption
        {
            [!AvonicSelectOption.ValueProperty] = new Binding(nameof(City.Id)),
            [!AvonicSelectOption.ContentProperty] = new Binding(nameof(City.Name)),
            [!AvonicSelectOption.IsEnabledProperty] = new Binding("!" + nameof(City.Closed)),
        };
    });

    private static ObservableCollection<City> Cities() => [new(1, "Oslo"), new(2, "Lima"), new(3, "Pune", closed: true)];

    private static string[] Texts(AvonicSelect select) => select.Items.Select(option => option.Text).ToArray();

    private static object?[] Values(AvonicSelect select) => select.Items.Select(option => option.OptionValue).ToArray();

    /// <summary>What the app hears: a change of the value, from anywhere, and <c>ionChange</c>.</summary>
    private static List<string> Heard(AvonicSelect select)
    {
        var heard = new List<string>();
        select.PropertyChanged += (_, e) =>
        {
            if (e.Property == AvonicSelect.ValueProperty)
            {
                heard.Add($"Value {e.NewValue}");
            }
        };
        select.IonChange += (_, e) => heard.Add($"ionChange {e.Value}");
        return heard;
    }

    // ── The options of the items ─────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void The_Template_Gives_An_Option_Per_Item_With_Its_Value_Text_And_State()
    {
        var select = new AvonicSelect { ItemsSource = Cities(), ItemTemplate = Template() };

        Assert.Equal([1, 2, 3], Values(select));
        Assert.Equal(["Oslo", "Lima", "Pune"], Texts(select));
        Assert.Equal([true, true, false], select.Items.Select(option => option.IsEnabled));
    }

    [AvaloniaFact]
    public void Without_A_Template_The_Value_Is_The_Item_And_The_Text_Its_Members_Or_ToString()
    {
        var cities = Cities();
        var select = new AvonicSelect { ItemsSource = cities, Value = cities[1] };
        Assert.Equal(cities, Values(select));
        Assert.Equal("City 2", select.DisplayText);

        select.DisplayMemberBinding = new Binding(nameof(City.Name));
        Assert.Equal(cities, Values(select));
        Assert.Equal("Lima", select.DisplayText);

        select.DisplayMemberBinding = new Binding(nameof(City.Id)) { StringFormat = "No. {0}" };
        Assert.Equal("No. 2", select.DisplayText);

        select.DisplayMemberBinding = null;
        Assert.Equal("City 2", select.DisplayText);
    }

    [AvaloniaFact]
    public void A_Template_With_Another_Root_Is_The_Text_Of_An_Option_Whose_Value_Is_The_Item()
    {
        var cities = Cities();
        var select = new AvonicSelect
        {
            ItemsSource = cities,
            ItemTemplate = new FuncDataTemplate<City>((_, _) => new TextBlock { [!TextBlock.TextProperty] = new Binding(nameof(City.Name)) }),
            Value = cities[0],
        };
        Assert.Equal("Oslo", select.DisplayText);
        cities[0].Name = "Christiania";
        Assert.Equal("Christiania", select.DisplayText);
    }

    [AvaloniaFact]
    public void An_Item_The_Template_Doesnt_Match_Has_The_Option_It_Would_Have_Without_One()
    {
        var select = new AvonicSelect { ItemsSource = new object[] { new City(1, "Oslo"), "Elsewhere" }, ItemTemplate = Template() };
        Assert.Equal([1, "Elsewhere"], Values(select));
        Assert.Equal(["Oslo", "Elsewhere"], Texts(select));
    }

    [AvaloniaFact]
    public void An_Item_That_Is_An_Option_Is_Its_Own()
    {
        var own = new AvonicSelectOption { Value = "own", Content = "Own" };
        var select = new AvonicSelect { ItemsSource = new[] { own }, ItemTemplate = Template(), Value = "own" };
        Assert.Same(own, Assert.Single(select.Items));
        Assert.Equal("Own", select.DisplayText);

        // And stays so when the options are made again.
        select.ItemTemplate = null;
        Assert.Same(own, Assert.Single(select.Items));
        Assert.Same(select, own.Parent);
    }

    private sealed record Size(int Width, string Unit);

    [AvaloniaFact]
    public void Numbers_Strings_Enums_And_Records_Match_By_Equality()
    {
        Assert.Equal("7", new AvonicSelect { ItemsSource = new[] { 5, 7 }, Value = 7 }.DisplayText);
        Assert.Equal("b", new AvonicSelect { ItemsSource = new List<string> { "a", "b" }, Value = "b" }.DisplayText);
        Assert.Equal("Popover", new AvonicSelect { ItemsSource = Enum.GetValues<SelectInterface>(), Value = SelectInterface.Popover }.DisplayText);
        Assert.Equal("Size { Width = 2, Unit = cm }",
            new AvonicSelect { ItemsSource = new[] { new Size(1, "cm"), new Size(2, "cm") }, Value = new Size(2, "cm") }.DisplayText);

        // An iterator, which has no list of its own.
        Assert.Equal("4", new AvonicSelect { ItemsSource = Enumerable.Range(3, 2), Value = 4 }.DisplayText);
    }

    [AvaloniaFact]
    public void CompareWith_Finds_The_Item_By_A_Property_Or_A_Function()
    {
        var select = new AvonicSelect
        {
            ItemsSource = Cities(),
            DisplayMemberBinding = new Binding(nameof(City.Name)),
            Value = new City(2, "another instance"),
        };
        Assert.Equal("", select.DisplayText);
        select.CompareWith = nameof(City.Id);
        Assert.Equal("Lima", select.DisplayText);
        select.CompareWith = (Func<object?, object?, bool>)((a, b) => (a as City)?.Id == (b as City)?.Id - 1);
        Assert.Equal("Pune", select.DisplayText);
    }

    [AvaloniaFact]
    public void Selected_Text_Wins_Over_An_Items()
    {
        var select = new AvonicSelect { ItemsSource = new[] { "a" }, Value = "a", SelectedText = "Chosen" };
        Assert.Equal("Chosen", select.DisplayText);
    }

    // ── The value ────────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void A_Value_Set_Before_Its_Option_Arrives_Shows_Then_And_Isnt_Changed()
    {
        var select = new AvonicSelect { Placeholder = "Pick one", ItemTemplate = Template(), Value = 2 };
        var heard = Heard(select);
        Assert.Equal("Pick one", select.DisplayText);

        var cities = new ObservableCollection<City>();
        select.ItemsSource = cities;
        Assert.Equal("Pick one", select.DisplayText);
        cities.Add(new City(1, "Oslo"));
        Assert.Equal("Pick one", select.DisplayText);
        cities.Add(new City(2, "Lima"));
        Assert.Equal("Lima", select.DisplayText);

        // Out and back, as a list loaded again: the value stays (select.js never sets it for its options), and so finds it again.
        cities.Clear();
        Assert.Equal("Pick one", select.DisplayText);
        Assert.Equal(2, select.Value);
        cities.Add(new City(2, "Lima again"));
        Assert.Equal("Lima again", select.DisplayText);

        select.ItemsSource = null;
        Assert.Equal("Pick one", select.DisplayText);
        Assert.Equal(2, select.Value);
        Assert.Empty(heard);
    }

    [AvaloniaFact]
    public void A_New_Source_With_The_Chosen_Option_Never_Shows_The_Select_Empty()
    {
        var select = new AvonicSelect { ItemsSource = new[] { "a", "b" }, Value = "b", Placeholder = "Pick one" };
        var texts = new List<string>();
        select.PropertyChanged += (_, e) =>
        {
            if (e.Property == AvonicSelect.DisplayTextProperty)
            {
                texts.Add((string)e.NewValue!);
            }
        };
        select.ItemsSource = new[] { "b", "c" };
        Assert.Equal("b", select.DisplayText);
        Assert.Empty(texts);
    }

    [AvaloniaFact]
    public void Two_Way_Bindings_From_A_Page_Write_Nothing_Until_The_User_Chooses()
    {
        using var stage = new Stage();
        var model = new CityPage();
        var page = new SelectFromData { Width = 390 };
        stage.Page.Children.Add(page);
        page.DataContext = model;
        stage.Render();
        var select = page.FindControl<AvonicSelect>("Templated")!;
        Assert.Equal("Lima", select.DisplayText);
        Assert.Equal(0, model.Writes);

        var open = select.Open();
        stage.After(Settled);
        var alert = Assert.IsType<AvonicAlert>(open.Result);
        Assert.Equal([false, true, false], alert.Inputs!.Select(input => input.Checked));
        Assert.Equal([false, false, true], alert.Inputs!.Select(input => input.Disabled));
        alert.Buttons![1].Handler!(1);
        Assert.Equal(1, model.City);
        Assert.Equal("Oslo", select.DisplayText);

        // The other select's value is the item itself.
        var member = page.FindControl<AvonicSelect>("Member")!;
        member.SetValueFromUser(model.Cities[1]);
        Assert.Same(model.Cities[1], model.Chosen);
        Assert.Equal("Lima", member.DisplayText);
        Assert.Equal(2, model.Writes);

        // A page whose data context goes takes the options, and writes nothing to the model it leaves.
        page.DataContext = null;
        Assert.Empty(select.Items);
        Assert.Equal(2, model.Writes);
    }

    [AvaloniaFact]
    public void Several_Items_Are_Written_In_The_Models_Kind_Of_List()
    {
        var cities = Cities();
        var select = new AvonicSelect
        {
            Multiple = true,
            ItemsSource = cities,
            DisplayMemberBinding = new Binding(nameof(City.Name)),
            Value = new[] { cities[2], cities[0] },
        };
        Assert.Equal("Pune, Oslo", select.DisplayText);

        select.SetValueFromUser(new object?[] { cities[0], cities[1] });
        Assert.Equal([cities[0], cities[1]], Assert.IsType<City[]>(select.Value));
        Assert.Equal("Oslo, Lima", select.DisplayText);

        // The one that's gone has no text; it's still in the value.
        cities.RemoveAt(0);
        Assert.Equal("Lima", select.DisplayText);
        Assert.Equal(2, ((City[])select.Value!).Length);
    }

    [AvaloniaFact]
    public void A_Validation_Error_Stays_When_The_Options_Change()
    {
        var cities = Cities();
        var select = new AvonicSelect { ItemsSource = cities, ItemTemplate = Template(), Value = 2 };
        DataValidationErrors.SetErrors(select, ["Not there"]);
        Assert.Equal("Not there", select.ShownErrorText);
        cities.RemoveAt(1);
        select.ItemsSource = Cities();
        Assert.Equal("Not there", select.ShownErrorText);
        Assert.Equal("Lima", select.DisplayText);
    }

    [AvaloniaTheory]
    [InlineData(SelectInterface.Alert)]
    [InlineData(SelectInterface.ActionSheet)]
    [InlineData(SelectInterface.Popover)]
    [InlineData(SelectInterface.Modal)]
    public void A_Null_Item_Is_A_Choice_Of_Nothing(SelectInterface kind)
    {
        // Ionic's value of null is a value, not the option's text; Avonic's null is its undefined, so a null item is what clears it.
        using var stage = new Stage();
        var select = Mount(stage, kind, new[] { null, "a" }, s =>
        {
            s.Value = "a";
            s.DisplayMemberBinding = new Binding { TargetNullValue = "None" };
            s.Placeholder = "Pick one";
        });
        Assert.Equal([null, "a"], Values(select));
        Assert.Equal(["None", "a"], Texts(select));

        var heard = Heard(select);
        var overlay = Opened(stage, select);
        Assert.Equal([false, true], Checked(overlay));
        var rows = overlay.GetVisualDescendants().OfType<AvonicItem>().ToList();
        Assert.Equal(kind is SelectInterface.Popover or SelectInterface.Modal ? 2 : 0, rows.Count);
        Assert.Equal(rows.Skip(1), rows.Where(row => row.Classes.Contains("item-radio-checked")));
        Choose(stage, overlay, 0);
        Assert.Null(select.Value);
        Assert.Equal(rows.Take(1), rows.Where(row => row.Classes.Contains("item-radio-checked")));
        Assert.Equal(["Value ", "ionChange "], heard);
        Assert.Equal("Pick one", select.DisplayText);
    }

    [AvaloniaFact]
    public void A_Null_Item_Among_Models_Has_The_Display_Members_Fallback()
    {
        var select = new AvonicSelect
        {
            ItemsSource = new[] { null, new City(1, "Oslo") },
            DisplayMemberBinding = new Binding(nameof(City.Name)) { FallbackValue = "None" },
        };
        Assert.Equal(["None", "Oslo"], Texts(select));
        Assert.Null(select.Items[0].OptionValue);
    }

    [AvaloniaFact]
    public void Equal_Items_Each_Have_An_Option_And_The_First_Gives_The_Text()
    {
        var items = new ObservableCollection<string> { "a", "b", "a" };
        var select = new AvonicSelect { ItemsSource = items, Value = "a" };
        Assert.Equal(["a", "b", "a"], Texts(select));
        items.RemoveAt(0);
        Assert.Equal(["b", "a"], Texts(select));
        Assert.Equal("a", select.DisplayText);
    }

    // ── The collection's changes ─────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void Each_Change_Of_The_Collection_Changes_Only_Its_Options()
    {
        var cities = Cities();
        var built = 0;
        var select = new AvonicSelect { ItemsSource = cities, ItemTemplate = Template(() => built++), Value = 2 };
        var heard = Heard(select);
        var (oslo, lima, pune) = (select.Items[0], select.Items[1], select.Items[2]);
        Assert.Equal(3, built);

        cities.Insert(1, new City(4, "Bern"));
        Assert.Equal(["Oslo", "Bern", "Lima", "Pune"], Texts(select));
        var bern = select.Items[1];
        Assert.Equal([oslo, bern, lima, pune], select.Items);

        cities.Move(2, 0);
        Assert.Equal([lima, oslo, bern, pune], select.Items);
        Assert.Equal("Lima", select.DisplayText);

        cities.Move(0, 3);
        Assert.Equal([oslo, bern, pune, lima], select.Items);

        cities[1] = new City(5, "Rome");
        Assert.Equal(["Oslo", "Rome", "Pune", "Lima"], Texts(select));
        Assert.Null(bern.Parent);
        Assert.Equal(5, built);

        // The chosen one replaced: the text is the new one's if its value is the same.
        cities[3] = new City(2, "Cuzco");
        Assert.Equal("Cuzco", select.DisplayText);

        cities.RemoveAt(3);
        Assert.Equal("", select.DisplayText);
        Assert.Equal(["Oslo", "Rome", "Pune"], Texts(select));
        Assert.Equal(oslo, select.Items[0]);

        cities.Clear();
        Assert.Empty(select.Items);
        Assert.Equal(2, select.Value);
        Assert.Empty(heard);
    }

    [AvaloniaFact]
    public void Several_At_Once_Are_Followed()
    {
        var items = new AvaloniaList<string> { "a", "b", "c", "d", "e" };
        var select = new AvonicSelect { ItemsSource = items };

        void Same() => Assert.Equal(items, Texts(select));

        items.InsertRange(1, ["x", "y"]);
        Same();
        items.MoveRange(1, 2, 5);
        Same();
        items.MoveRange(3, 2, 0);
        Same();
        items.RemoveRange(2, 3);
        Same();
        items.RemoveAll(["a", "e"]);
        Same();
        items.Clear();
        Same();
    }

    /// <summary>A list that says what the test tells it to, after it has changed.</summary>
    private sealed class Says<T> : List<T>, INotifyCollectionChanged
    {
        public event NotifyCollectionChangedEventHandler? CollectionChanged;

        public void Raise(NotifyCollectionChangedEventArgs e) => CollectionChanged?.Invoke(this, e);
    }

    [AvaloniaFact]
    public void A_Change_That_Doesnt_Add_Up_Reads_The_Collection_Again()
    {
        var items = new Says<string> { "a", "b" };
        var select = new AvonicSelect { ItemsSource = items };

        // Without an index, which the event allows.
        items.Add("c");
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)"c"));
        Assert.Equal(items, Texts(select));

        items.Remove("a");
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, (object)"a"));
        Assert.Equal(items, Texts(select));

        // Two changes, and the first heard after both.
        items.Add("d");
        items.Add("e");
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)"d", 2));
        Assert.Equal(items, Texts(select));
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)"e", 3));
        Assert.Equal(items, Texts(select));

        // Several out, one in.
        items.RemoveRange(0, 2);
        items.Insert(0, "z");
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, new[] { "z" }, new[] { "b", "c" }, 0));
        Assert.Equal(items, Texts(select));

        (items[0], items[2]) = (items[2], items[0]);
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        Assert.Equal(items, Texts(select));
    }

    [AvaloniaFact]
    public async Task A_Collection_Changed_On_Another_Thread_Is_Followed_On_The_UI_Thread()
    {
        var items = new ObservableCollection<int> { 0 };
        var select = new AvonicSelect { ItemsSource = items, Value = 3 };
        await Task.Run(() =>
        {
            for (var i = 1; i <= 4; i++)
            {
                items.Add(i);
            }

            items.RemoveAt(0);
        }, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(["1", "2", "3", "4"], Texts(select));
        Assert.Equal("3", select.DisplayText);
    }

    [AvaloniaFact]
    public void A_Change_Leaves_The_Options_Before_And_After_It_Where_They_Are()
    {
        var items = new ObservableCollection<string> { "a", "b", "c", "d" };
        var select = new AvonicSelect { ItemsSource = items };
        var heard = new List<string>();
        select.Items.CollectionChanged += (_, e) => heard.Add(e.Action == NotifyCollectionChangedAction.Add
            ? $"+{e.NewItems!.Count} at {e.NewStartingIndex}"
            : $"-{e.OldItems!.Count} at {e.OldStartingIndex}");
        items.Insert(2, "x");
        items.RemoveAt(1);
        items[1] = "y";
        items.Add("z");
        Assert.Equal(["+1 at 2", "-1 at 1", "-1 at 1", "+1 at 1", "+1 at 4"], heard);
    }

    [AvaloniaFact]
    public void An_Event_Of_A_Change_Already_Seen_Reads_No_Option_Again()
    {
        var items = new Says<string> { "a", "b" };
        var compared = 0;
        var select = new AvonicSelect
        {
            Value = "b",
            CompareWith = (Func<object?, object?, bool>)((one, other) =>
            {
                compared++;
                return Equals(one, other);
            }),
            ItemsSource = items,
        };
        var change = new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)"c", 2);
        items.Add("c");
        compared = 0;
        items.Raise(change);
        Assert.NotEqual(0, compared);
        compared = 0;
        items.Raise(change);
        Assert.Equal(0, compared);
        Assert.Equal(["a", "b", "c"], Texts(select));
    }

    [AvaloniaFact]
    public void Numbers_Keep_Their_Options()
    {
        // Boxed anew at each read of the collection.
        var items = new ObservableCollection<int> { 1, 2 };
        var select = new AvonicSelect { ItemsSource = items };
        var (one, two) = (select.Items[0], select.Items[1]);
        items.Insert(1, 3);
        items.Move(0, 2);
        Assert.Equal(["3", "2", "1"], Texts(select));
        Assert.Same(two, select.Items[1]);
        Assert.Same(one, select.Items[2]);
    }

    [AvaloniaFact]
    public void The_Same_Item_Twice_Has_Two_Options()
    {
        var items = new Says<string> { "a", "b" };
        var select = new AvonicSelect { ItemsSource = items };
        var (a, b) = (select.Items[0], select.Items[1]);

        // Several changes in one: only one of the two can have the option there was.
        items.Clear();
        items.AddRange(["b", "b", "a"]);
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)"b", 0));
        Assert.Equal(["b", "b", "a"], Texts(select));
        Assert.Same(b, select.Items[0]);
        Assert.NotSame(b, select.Items[1]);
        Assert.Same(a, select.Items[2]);
    }

    [AvaloniaFact]
    public async Task Changes_Heard_After_The_Last_Of_Them_Are_Not_Made_Twice()
    {
        var items = new ObservableCollection<string> { "a", "b" };
        var built = 0;
        var changes = 0;
        var select = new AvonicSelect
        {
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((text, _) =>
            {
                built++;
                return new AvonicSelectOption { Value = text, Content = text };
            }),
        };
        built = 0;
        select.Items.CollectionChanged += (_, _) => changes++;
        await Task.Run(() =>
        {
            for (var i = 0; i < 500; i++)
            {
                items.Add($"{i}");
            }

            items.Move(501, 0);
            items[1] = "z";
            items.Move(0, 5);
        }, TestContext.Current.CancellationToken);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(items, Texts(select));

        // All 503 events are heard: the first makes the 501 options, and the replaced one is made again at its own.
        Assert.InRange(built, 501, 502);
        Assert.InRange(changes, 1, 4);
    }

    [AvaloniaFact]
    public void A_Collection_Another_Thread_Is_Still_Changing_Can_Be_Read()
    {
        var items = new ObservableCollection<int>();
        var select = new AvonicSelect { ItemsSource = items };
        var worker = Task.Run(() =>
        {
            for (var i = 0; i < 3000; i++)
            {
                items.Add(i);
                if (i % 3 == 0)
                {
                    items.RemoveAt(items.Count - 1);
                }
            }
        }, TestContext.Current.CancellationToken);
        while (!worker.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
        }

        Dispatcher.UIThread.RunJobs();
        Assert.True(worker.IsCompletedSuccessfully);
        Assert.Equal(items.Select(item => $"{item}"), Texts(select));
    }

    [AvaloniaFact]
    public void A_Change_Within_A_Change_Leaves_The_Collections_Order()
    {
        // An AvaloniaList lets a listener change it, whose event then comes before the one it's in.
        var items = new AvaloniaList<string> { "a", "b", "c" };
        var once = true;
        items.CollectionChanged += (_, _) =>
        {
            if (once)
            {
                once = false;
                items.Move(0, 2);
            }
        };
        var select = new AvonicSelect { ItemsSource = items };
        items[0] = "x";
        Assert.Equal(["b", "c", "x"], items);
        Assert.Equal(items, Texts(select));
    }

    [AvaloniaFact]
    public void A_Reset_Or_An_Item_Put_In_Its_Own_Place_Reads_It_Again()
    {
        var items = new Says<string> { "a", "b" };
        var suffix = "";
        var select = new AvonicSelect
        {
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((text, _) => new AvonicSelectOption { Value = text, Content = text + suffix }),
        };
        suffix = "!";

        // Heard late, of an item that's no longer at that place: what's there now keeps its option.
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, (object)"c", "b", 1));
        Assert.Equal(["a", "b"], Texts(select));
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, (object)"b", "b", 1));
        Assert.Equal(["a", "b!"], Texts(select));
        items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        Assert.Equal(["a!", "b!"], Texts(select));
    }

    [AvaloniaFact]
    public void An_Equal_Record_In_Place_Of_Another_Is_The_New_One()
    {
        var before = new Size(1, "cm");
        var now = new Size(1, "cm");
        var items = new ObservableCollection<Size> { before };
        var select = new AvonicSelect { ItemsSource = items };
        items[0] = now;
        Assert.Same(now, select.Items[0].Value);

        // Also where the event isn't of that place, as of one of several changes heard late.
        var says = new Says<Size> { before };
        select.ItemsSource = says;
        says[0] = now;
        says.Add(new Size(2, "cm"));
        says.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, (object)says[1], 1));
        Assert.Same(now, select.Items[0].Value);
    }

    [AvaloniaFact]
    public void A_Source_Thats_Replaced_Is_No_Longer_Followed()
    {
        var before = new ObservableCollection<string> { "a" };
        var select = new AvonicSelect { ItemsSource = before };
        select.ItemsSource = new[] { "b" };
        var option = select.Items[0];
        before.Add("c");
        before.Clear();
        Assert.Equal(["b"], Texts(select));
        Assert.Same(option, select.Items[0]);
        select.ItemsSource = null;
        before.Add("d");
        Assert.Empty(select.Items);
    }

    // ── An item's own changes ────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void An_Items_Own_Changes_Reach_Its_Option_And_The_Text()
    {
        var cities = Cities();
        var select = new AvonicSelect { ItemsSource = cities, ItemTemplate = Template(), Value = 2 };
        cities[1].Name = "Cuzco";
        Assert.Equal("Cuzco", select.DisplayText);
        cities[1].Closed = true;
        Assert.False(select.Items[1].IsEnabled);
        cities[1].Id = 9;
        Assert.Equal("", select.DisplayText);
        Assert.Equal(2, select.Value);
        cities[0].Id = 2;
        Assert.Equal("Oslo", select.DisplayText);

        select.ItemTemplate = null;
        select.DisplayMemberBinding = new Binding(nameof(City.Name));
        select.Value = cities[0];
        cities[0].Name = "Christiania";
        Assert.Equal("Christiania", select.DisplayText);
    }

    // ── While an interface is open ───────────────────────────────────────────────────────────

    private static AvonicSelect Mount(Stage stage, SelectInterface kind, IEnumerable source, Action<AvonicSelect>? set = null)
    {
        var select = new AvonicSelect { Label = "City", Interface = kind, Width = 390, ItemsSource = source };
        set?.Invoke(select);
        stage.Page.Children.Add(select);
        stage.Render();
        return select;
    }

    private static AvonicOverlay Opened(Stage stage, AvonicSelect select)
    {
        var open = select.Open(select.Interface == SelectInterface.Popover ? new PopoverEvent(select, null) : null);
        stage.After(Settled);
        stage.Render();
        Assert.True(open.IsCompletedSuccessfully);
        return open.Result!;
    }

    /// <summary>What an interface has of the options: their text, a * for the chosen, a - for the disabled.</summary>
    private static string[] Shown(AvonicOverlay overlay) => overlay switch
    {
        AvonicAlert alert => alert.Inputs!.Select(input => Line(input.Label, input.Checked, input.Disabled)).ToArray(),
        AvonicActionSheet sheet => sheet.Buttons!.Where(button => button.Role != "cancel")
            .Select(button => Line(button.Text, Equals(button.HtmlAttributes!["aria-checked"], "true"), button.Disabled)).ToArray(),
        _ => Rows(overlay).Select(row => Line(row.Option.Text, row.Option.Checked, row.Option.Disabled)).ToArray(),
    };

    private static string Line(string? text, bool on, bool disabled) => $"{text}{(on ? "*" : "")}{(disabled ? "-" : "")}";

    private static bool[] Checked(AvonicOverlay overlay) => Shown(overlay).Select(line => line.Contains('*')).ToArray();

    private static IReadOnlyList<(SelectOverlayOption Option, AvonicItem Item, Control Control)> Rows(AvonicOverlay overlay) => overlay switch
    {
        AvonicPopover { Content: AvonicSelectPopover content } => content.OptionList!.Rows,
        AvonicModal { Content: AvonicSelectModal content } => content.OptionList!.Rows,
        _ => throw new InvalidOperationException(),
    };

    /// <summary>The user's choice of an option: a click on it, and on OK in the alert.</summary>
    private static void Choose(Stage stage, AvonicOverlay overlay, int index)
    {
        void Click(Visual visual) =>
            stage.Click(visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), stage.Window)!.Value);

        if (overlay is AvonicPopover or AvonicModal)
        {
            Click(Rows(overlay)[index].Item);
        }
        else
        {
            Click(overlay.GetVisualDescendants().OfType<Control>()
                .Where(control => control.Classes.Contains(AvonicSelect.OptionClass) && control.Focusable).ElementAt(index));
            if (overlay is AvonicAlert)
            {
                stage.Render();
                Click(overlay.GetVisualDescendants().OfType<AlertActionButton>().Last());
            }
        }

        stage.After(Settled);
    }

    [AvaloniaTheory]
    [InlineData(SelectInterface.Alert)]
    [InlineData(SelectInterface.ActionSheet)]
    [InlineData(SelectInterface.Popover)]
    [InlineData(SelectInterface.Modal)]
    public void An_Open_Interface_Follows_The_Collection_And_Its_Items(SelectInterface kind)
    {
        using var stage = new Stage();
        var cities = Cities();
        var select = Mount(stage, kind, cities, s =>
        {
            s.ItemTemplate = Template();
            s.Value = 2;
        });

        // Opened right after a change, with no turn of the dispatcher between.
        cities.Insert(0, new City(4, "Bern"));
        var overlay = Opened(stage, select);
        Assert.Equal(["Bern", "Oslo", "Lima*", "Pune-"], Shown(overlay));

        cities.RemoveAt(1);
        cities.Add(new City(5, "Rome"));
        cities[2].Closed = false;
        cities[0].Name = "Basel";
        cities.Move(3, 1);
        stage.Render();
        Assert.Equal(["Basel", "Rome", "Lima*", "Pune"], Shown(overlay));

        select.ItemsSource = new[] { new City(7, "Kyiv"), new City(2, "Cuzco") };
        stage.Render();
        Assert.Equal(["Kyiv", "Cuzco*"], Shown(overlay));

        // The chosen one gone: none is, and a choice from what's there now is the item's own value.
        select.ItemsSource = cities = [new City(8, "Riga"), new City(9, "Baku")];
        stage.Render();
        Assert.Equal(["Riga", "Baku"], Shown(overlay));
        var heard = Heard(select);
        Choose(stage, overlay, 1);
        Assert.Equal(["Value 9", "ionChange 9"], heard);
        Assert.Equal("Baku", select.DisplayText);
        Assert.Null(select.Overlay);
    }

    // ── The API's rules, which are ItemsControl's ────────────────────────────────────────────

    [AvaloniaFact]
    public void A_Source_With_Options_Already_Written_Throws_And_Leaves_Them()
    {
        var select = new AvonicSelect { Items = { new AvonicSelectOption { Value = "a", Content = "A" } }, Value = "a" };
        Assert.Throws<InvalidOperationException>(() => select.ItemsSource = new[] { "b" });
        Assert.Equal("A", select.DisplayText);

        // Back to none, as a binding that lost its data context: the app's own options stay, and can change.
        select.ItemsSource = null;
        Assert.Equal("A", select.DisplayText);
        select.Items.Add(new AvonicSelectOption { Value = "b" });
        Assert.Equal(2, select.Items.Count);
    }

    [AvaloniaFact]
    public void Items_Cant_Be_Changed_While_There_Is_A_Source()
    {
        var select = new AvonicSelect { ItemsSource = new[] { "a", "b", "c" }, Value = "a" };
        var before = select.Items.ToList();
        var option = new AvonicSelectOption { Value = "x" };
        foreach (var change in new Action[]
                 {
                     () => select.Items.Add(option),
                     () => select.Items.AddRange([option]),
                     () => select.Items.Insert(0, option),
                     () => select.Items.InsertRange(0, [option]),
                     () => select.Items.Remove(before[0]),
                     () => select.Items.RemoveAt(0),
                     () => select.Items.RemoveRange(0, 1),
                     () => select.Items.RemoveAll([before[0]]),
                     () => select.Items.Clear(),
                     () => select.Items[1] = option,
                     () => select.Items.Move(0, 2),
                     () => select.Items.MoveRange(0, 2, 2),
                     () => ((IList)select.Items).Add(option),
                 })
        {
            Assert.Throws<InvalidOperationException>(change);
            Assert.Equal(before, select.Items);
            Assert.All(before, made => Assert.Same(select, made.Parent));
            Assert.Null(option.Parent);
        }

        // Refused before it's done, where the list allows it.
        var heard = 0;
        select.Items.CollectionChanged += (_, _) => heard++;
        Assert.Throws<InvalidOperationException>(() => select.Items.RemoveRange(0, 1));
        Assert.Equal(0, heard);

        // An option put back is followed as it was: once.
        before[0].Content = "A";
        Assert.Equal("A", select.DisplayText);

        select.ItemsSource = null;
        Assert.Empty(select.Items);
        select.Items.Add(option);
        Assert.Same(option, Assert.Single(select.Items));
    }

    [AvaloniaFact]
    public void A_Template_And_A_Display_Member_Together_Throw()
    {
        var select = new AvonicSelect { ItemTemplate = Template() };
        Assert.Throws<InvalidOperationException>(() => select.DisplayMemberBinding = new Binding(nameof(City.Name)));
        select = new AvonicSelect { DisplayMemberBinding = new Binding(nameof(City.Name)) };
        Assert.Throws<InvalidOperationException>(() => select.ItemTemplate = Template());
    }

    [AvaloniaFact]
    public void What_A_Binding_Would_Drop_Is_Logged()
    {
        // Avalonia's binding swallows an exception from setting its property, on a ListBox too: nothing would say why it's empty.
        using var log = new ErrorLog();
        var page = new Border { DataContext = null };
        var select = new AvonicSelect { Items = { new AvonicSelectOption { Value = "a" } }, [!AvonicSelect.ItemsSourceProperty] = new Binding(nameof(CityPage.Cities)) };
        page.Child = select;
        Assert.Equal(0, log.Logged("[ion-select] {Property}"));
        page.DataContext = new CityPage();
        Assert.Equal(1, log.Logged("[ion-select] {Property}"));
        Assert.Single(select.Items);
    }

    [AvaloniaFact]
    public void An_Item_Whose_Template_Throws_Is_Logged_And_Cant_Be_Chosen_And_The_Rest_Have_Theirs()
    {
        using var log = new ErrorLog();
        var items = new ObservableCollection<string> { "a", "bad" };
        var select = new AvonicSelect
        {
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((text, _) =>
                text == "bad" ? throw new FormatException() : new AvonicSelectOption { Value = text, Content = text.ToUpperInvariant() }),
        };
        Assert.Equal(1, log.Logged("[ion-select] ItemTemplate"));
        items.Add("c");
        items.Move(0, 2);
        Assert.Equal(["bad", "C", "A"], Texts(select));
        Assert.Equal([false, true, true], select.Items.Select(option => option.IsEnabled));
        Assert.Equal(1, log.Logged("[ion-select] ItemTemplate"));
    }

    [AvaloniaFact]
    public void A_Collection_Changed_While_Its_Options_Are_Made_Is_Read_Again()
    {
        // By the template, as a getter that fills its list when it's first read.
        var items = new ObservableCollection<string> { "a", "b" };
        var select = new AvonicSelect
        {
            Value = "c",
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((text, _) =>
            {
                if (!items.Contains("c"))
                {
                    items.Insert(0, "c");
                }

                return new AvonicSelectOption { Value = text, Content = text };
            }),
        };
        Assert.Equal(["c", "a", "b"], Texts(select));
        Assert.Equal("c", select.DisplayText);

        // And by a listener of the options, between two of their changes.
        select.Items.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Remove && items.Count == 2)
            {
                items.Add("d");
            }
        };
        items.RemoveAt(1);
        Assert.Equal(["c", "b", "d"], Texts(select));
        items[1] = "e";
        Assert.Equal(["c", "e", "d"], Texts(select));
    }

    [AvaloniaFact]
    public void A_New_Template_Or_A_Reset_While_The_Options_Are_Made_Isnt_Lost()
    {
        var items = new Says<string> { "a", "b" };
        var suffix = "";
        AvonicSelect select = null!;
        FuncDataTemplate<string> With(Action? first) => new((text, _) =>
        {
            var option = new AvonicSelectOption { Value = text, Content = text + suffix };
            (first, var now) = (null, first);
            now?.Invoke();
            return option;
        });

        select = new AvonicSelect { ItemsSource = items };
        select.ItemTemplate = With(() =>
        {
            suffix = "!";
            items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        });
        Assert.Equal(["a!", "b!"], Texts(select));

        select.ItemTemplate = With(() =>
        {
            suffix = "?";
            items.Raise(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, (object)"a", "a", 0));
        });
        Assert.Equal(["a?", "b?"], Texts(select));

        select.ItemTemplate = With(() => select.ItemTemplate = new FuncDataTemplate<string>((text, _) => new AvonicSelectOption { Content = $"new {text}" }));
        Assert.Equal(["new a", "new b"], Texts(select));
    }

    [AvaloniaFact]
    public void A_Listener_Of_The_Text_Can_Take_The_Source_Away_And_Give_Another()
    {
        var select = new AvonicSelect { ItemsSource = new[] { "a" }, Value = "b" };
        select.PropertyChanged += (_, e) =>
        {
            if (e.Property == AvonicSelect.DisplayTextProperty && select.DisplayText == "b")
            {
                select.ItemsSource = null;
                select.ItemsSource = new[] { "c", "d" };
            }
        };
        select.ItemsSource = new[] { "b" };
        Assert.Equal(["c", "d"], Texts(select));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Listener_Can_Write_The_Apps_Own_Options_Once_The_Source_Is_Taken_Away(bool hearsItems)
    {
        var select = new AvonicSelect { ItemsSource = new[] { "a" }, Value = "a" };
        void AddOwn()
        {
            if (select is { ItemsSource: null, Items.Count: 0 })
            {
                select.Items.Add(new AvonicSelectOption { Value = "own" });
            }
        }

        if (hearsItems)
        {
            select.Items.CollectionChanged += (_, _) => AddOwn();
        }
        else
        {
            select.PropertyChanged += (_, e) =>
            {
                if (e.Property == AvonicSelect.DisplayTextProperty)
                {
                    AddOwn();
                }
            };
        }

        select.ItemsSource = null;
        select.Items.Add(new AvonicSelectOption { Value = "another" });
        Assert.Equal(["own", "another"], select.Items.Select(option => option.Value));
    }

    [AvaloniaFact]
    public void A_Source_Taken_Away_While_Its_Options_Are_Made_Can_Be_Followed_By_Another()
    {
        var select = new AvonicSelect { Value = "b" };
        select.Items.CollectionChanged += (_, _) =>
        {
            if (select.Items.Any(option => Equals(option.Value, "b")))
            {
                select.ItemsSource = null;
            }
        };
        select.PropertyChanged += (_, e) =>
        {
            // The first source's options are still there: they're taken away once this one is done.
            if (e.Property == AvonicSelect.DisplayTextProperty && select.DisplayText == "b")
            {
                select.ItemsSource = new[] { "c" };
            }
        };
        select.ItemsSource = new[] { "b" };
        Assert.Equal(["c"], Texts(select));
    }

    [AvaloniaFact]
    public void A_Source_Taken_Away_By_A_Listener_That_Then_Throws_Is_Gone()
    {
        using var log = new ErrorLog();
        var select = new AvonicSelect { Value = "b" };
        select.PropertyChanged += (_, e) =>
        {
            if (e.Property == AvonicSelect.DisplayTextProperty && select.DisplayText == "b")
            {
                select.ItemsSource = null;
                throw new FormatException();
            }
        };
        Assert.Throws<FormatException>(() => select.ItemsSource = new[] { "b" });
        Assert.Empty(select.Items);
        select.Items.Add(new AvonicSelectOption { Value = "own" });
        Assert.Single(select.Items);
    }

    [AvaloniaFact]
    public void After_A_Listener_That_Throws_The_Next_Change_Makes_The_Options_Again()
    {
        var items = new ObservableCollection<string> { "a", "c" };
        var select = new AvonicSelect { ItemsSource = items };
        var throws = true;
        select.Items.CollectionChanged += (_, e) =>
        {
            if (throws && e.Action == NotifyCollectionChangedAction.Add)
            {
                throws = false;
                throw new FormatException();
            }
        };
        Assert.Throws<FormatException>(() => items[0] = "b");
        items.Add("a");
        Assert.Equal(["b", "c", "a"], Texts(select));

        // And with none left, the app's own can be written, though it throws then too.
        select.Items.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Remove && !throws)
            {
                throws = true;
                throw new FormatException();
            }
        };
        using var log = new ErrorLog();
        Assert.Throws<FormatException>(() => select.ItemsSource = null);
        throws = false;
        select.Items.Add(new AvonicSelectOption { Value = "own" });
        Assert.Single(select.Items);
    }

    private sealed class Mute
    {
        public override string ToString() => throw new FormatException();
    }

    [AvaloniaFact]
    public void An_Item_Whose_ToString_Throws_Is_Logged_And_Has_No_Text()
    {
        using var log = new ErrorLog();
        var select = new AvonicSelect { ItemsSource = new[] { "x" } };
        select.ItemsSource = new object[] { new Mute(), "a" };
        Assert.Equal(["", "a"], Texts(select));
        Assert.Equal(1, log.Logged("[ion-select] ToString"));
    }

    [AvaloniaFact]
    public void A_New_Template_Makes_The_Options_Again()
    {
        var select = new AvonicSelect { ItemsSource = Cities(), ItemTemplate = Template(), Value = 2 };
        select.ItemTemplate = new FuncDataTemplate<City>((city, _) => new AvonicSelectOption { Value = city.Id, Content = city.Name.ToUpperInvariant() });
        Assert.Equal("LIMA", select.DisplayText);
        Assert.Equal(3, select.Items.Count);
    }

    // ── What reaches an option ───────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void Styles_Resources_And_The_Select_Reach_A_Made_Option_As_A_Written_One()
    {
        InstalledTheme.Run(_ =>
        {
            var page = new SelectFromData { DataContext = new CityPage(), Resources = { ["Test.Select.Description"] = "From the page" } };
            page.Styles.Add(new Style(x => x.OfType<AvonicSelectOption>())
            {
                Setters = { new Setter(AvonicSelectOption.LabelPlacementProperty, SelectOptionLabelPlacement.Start) },
            });
            using var scene = new Scene(page, 390, 844);
            var written = page.FindControl<AvonicSelect>("Written")!.Items[0];
            var made = page.FindControl<AvonicSelect>("Templated")!.Items[0];
            foreach (var option in new[] { written, made })
            {
                Assert.Equal(1, option.Value);
                Assert.Equal("Oslo", option.Text);
                Assert.Equal("From the page", option.Description);
                Assert.Equal(SelectOptionJustify.End, option.Justify);
                Assert.Equal(SelectOptionLabelPlacement.Start, option.LabelPlacement);
            }

            page.Resources["Test.Select.Description"] = "Changed";
            Assert.Equal("Changed", written.Description);
            Assert.Equal("Changed", made.Description);
        });
    }

    [AvaloniaFact]
    public void The_Accessible_Name_Has_The_Items_Text()
    {
        var items = new ObservableCollection<string>();
        var select = new AvonicSelect { Label = "Letter", ItemsSource = items, Value = "b" };
        using var scene = new Scene(select);
        var peer = ControlAutomationPeer.CreatePeerForElement(select);
        Assert.Equal("Letter", peer.GetName());
        items.Add("b");
        Assert.Equal("Letter, b", peer.GetName());
    }

    // ── Cost and life ────────────────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void A_Thousand_Items_Are_Made_Once_And_Opening_Makes_No_More()
    {
        using var stage = new Stage();
        var built = 0;
        var cities = Enumerable.Range(0, 1000).Select(i => new City(i, $"City {i}")).ToList();
        var changes = 0;
        var select = new AvonicSelect { Width = 390, ItemTemplate = Template(() => built++), Value = 999 };
        select.Items.CollectionChanged += (_, _) => changes++;
        select.ItemsSource = cities;
        Assert.Equal("City 999", select.DisplayText);
        Assert.Equal(1, changes);
        stage.Page.Children.Add(select);
        stage.Render();
        _ = select.Open();
        stage.After(Settled);
        Assert.Equal(1000, Assert.IsType<AvonicAlert>(select.Overlay).Inputs!.Count);
        Assert.Equal(1000, built);
    }

    [AvaloniaFact]
    public void A_Collection_And_Items_The_App_Keeps_Dont_Keep_The_Select()
    {
        InstalledTheme.Run(_ =>
        {
            var cities = Cities();
            var page = new Border();
            using var scene = new Scene(page);
            foreach (var templated in new[] { true, false })
            {
                var weak = ShowAndLeave(page, cities, templated);
                Assert.True(Leaks.Collected(weak));
            }

            cities.Add(new City(4, "Bern"));
            cities[0].Name = "Christiania";
        });
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndLeave(Border page, ObservableCollection<City> cities, bool templated)
    {
        var select = new AvonicSelect { ItemsSource = cities };
        if (templated)
        {
            select.ItemTemplate = Template();
        }
        else
        {
            select.DisplayMemberBinding = new Binding(nameof(City.Name));
        }

        page.Child = select;
        Dispatcher.UIThread.RunJobs();
        cities[0].Name += "!";
        Assert.Equal(cities[0].Name, select.Items[0].Text);
        page.Child = null;
        return new WeakReference(select);
    }
}
