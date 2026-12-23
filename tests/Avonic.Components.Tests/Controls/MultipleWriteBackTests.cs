using System.Collections;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using static Avonic.Components.Tests.Controls.AvonicLoadingCaptureTests;
using static Avonic.Components.Tests.Controls.AvonicDatetimeCaptureTests;
using Stage = Avonic.Components.Tests.Controls.AvonicPopoverTests.Stage;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A <c>value</c> with <c>multiple</c>, bound two-way to a view model's typed list, for the three components that have one (#380):
/// <c>select.js</c>' and <c>accordion-group.js</c>' <c>setValue</c> and <c>datetime.js</c>' <c>confirm</c> assign the new array to
/// <c>value</c>, which a framework's two-way binding hands to the app's own property, as the array type it is. Each through a
/// reflection binding and a compiled one, which convert differently.
/// </summary>
public class MultipleWriteBackTests
{
    private const double Settled = 600;

    /// <summary>A view model's list, whatever its declared type.</summary>
    private interface IModel
    {
        object? Current { get; }

        /// <summary>How many times it was set, by the binding or by the app.</summary>
        int Sets { get; }

        BindingBase Binding(bool compiled);
    }

    private sealed class Model<T>(T start) : IModel, INotifyPropertyChanged
    {
        private T _values = start;

        public event PropertyChangedEventHandler? PropertyChanged;

        public T Values
        {
            get => _values;
            set
            {
                Sets++;
                _values = Copy is null ? value : Copy(value);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Values)));
            }
        }

        public Func<T, T>? Copy { get; init; }

        public object? Current => _values;

        public int Sets { get; private set; }

        public BindingBase Binding(bool compiled) => compiled
            ? CompiledBinding.Create<Model<T>, T>(m => m.Values, source: this, mode: BindingMode.TwoWay)
            : new Binding(nameof(Values)) { Source = this, Mode = BindingMode.TwoWay };
    }

    /// <summary>The declared types, each with one value to start from.</summary>
    private static IModel ModelOf(string type, string first) => type switch
    {
        "object" => new Model<object?>(new object?[] { first }),
        "object[]" => new Model<object?[]>([first]),
        "string[]" => new Model<string[]>([first]),
        "List<string>" => new Model<List<string>>([first]),
        "List<object>" => new Model<List<object?>>([first]),
        "ObservableCollection<string>" => new Model<ObservableCollection<string>>([first]),
        "ObservableCollection<object>" => new Model<ObservableCollection<object?>>([first]),
        "IList<string>" => new Model<IList<string>>([first]),
        "IReadOnlyList<string>" => new Model<IReadOnlyList<string>>([first]),
        "IEnumerable<string>" => new Model<IEnumerable<string>>([first]),
        "IList" => new Model<IList>(new List<string> { first }),
        "null object" => new Model<object?>(null),
        "null string[]" => new Model<string[]?>(null),
        "null List<string>" => new Model<List<string>?>(null),
        "null ObservableCollection<string>" => new Model<ObservableCollection<string>?>(null),
        "null IReadOnlyList<string>" => new Model<IReadOnlyList<string>?>(null),
        "empty string[]" => new Model<string[]>([]),
        "empty List<string>" => new Model<List<string>>([]),
        "empty ObservableCollection<string>" => new Model<ObservableCollection<string>>([]),
        "ImmutableList<string>" => new Model<ImmutableList<string>>([first]),
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    /// <summary>What every one of the three writes back to.</summary>
    private static readonly string[] s_strings =
    [
        "string[]", "List<string>", "ObservableCollection<string>", "IList<string>", "IReadOnlyList<string>", "IEnumerable<string>", "IList",
        "null string[]", "null IReadOnlyList<string>", "empty string[]", "empty List<string>", "empty ObservableCollection<string>",
    ];

    /// <summary>The select and the accordion group, whose <c>Value</c> is an <c>object</c>, copy the list they have.</summary>
    public static TheoryData<string, bool> CopiedTypes() =>
        Both([.. s_strings, "object", "object[]", "List<object>", "ObservableCollection<object>", "null object"]);

    /// <summary>The datetime's is a <see cref="DatetimeValue"/>, which converts to the property's type, so a null one is no matter.</summary>
    public static TheoryData<string, bool> ConvertedTypes() =>
        Both([.. s_strings, "null object", "null List<string>", "null ObservableCollection<string>"]);

    /// <summary>Each type, through a reflection binding and a compiled one.</summary>
    private static TheoryData<string, bool> Both(string[] types)
    {
        var data = new TheoryData<string, bool>();
        foreach (var type in types)
        {
            data.Add(type, false);
            data.Add(type, true);
        }

        return data;
    }

    private static string Text(object? values) =>
        values is IEnumerable many and not string ? "[" + string.Join(",", many.Cast<object?>()) + "]" : values?.ToString() ?? "null";

    private static string With(string type, string first, string added) =>
        type.StartsWith("null ", StringComparison.Ordinal) || type.StartsWith("empty ", StringComparison.Ordinal) ? $"[{added}]" : $"[{first},{added}]";

    // ── ion-select ──────────────────────────────────────────────────────────────────────────

    private static AvonicSelect Select(Stage stage, IModel model, bool compiled, SelectInterface kind, List<object?> changes)
    {
        var select = AvonicSelectCaptureTests.Select("s", s => { s.Label = "Fruit"; s.Multiple = true; s.Interface = kind; });
        select.Bind(AvonicSelect.ValueProperty, model.Binding(compiled));
        select.IonChange += (_, e) => changes.Add(e.Value);
        stage.Page.Children.Add(new StackPanel { Width = 390, Children = { new AvonicList { Items = { new AvonicItem { Content = select } } } } });
        Stage.Settle();
        stage.Render();
        return select;
    }

    private static void Tap(Stage stage, Visual visual)
    {
        stage.Render();
        stage.Click(visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), stage.Window)!.Value);
    }

    /// <summary>Opens the select, taps the option at the index, and confirms where the interface asks for it.</summary>
    private static void Choose(Stage stage, AvonicSelect select, int option)
    {
        Tap(stage, select);
        stage.After(Settled);
        stage.Render();
        if (select.Overlay is AvonicAlert alert)
        {
            Tap(stage, alert.InputControls[option]);
            Tap(stage, alert.ButtonControls[1]);
        }
        else
        {
            var rows = ((AvonicOverlay)select.Overlay!).GetVisualDescendants().OfType<AvonicItem>()
                .Where(item => item.Classes.Contains(AvonicSelect.OptionClass)).ToList();
            Tap(stage, rows[option]);
        }

        stage.After(Settled);
    }

    [AvaloniaTheory]
    [MemberData(nameof(CopiedTypes))]
    public void Select_Writes_Back_The_Models_Type(string type, bool compiled)
    {
        using var stage = new Stage();
        var model = ModelOf(type, "apple");
        var changes = new List<object?>();
        var select = Select(stage, model, compiled, SelectInterface.Alert, changes);

        Choose(stage, select, 3);

        var expected = With(type, "apple", "grape");
        Assert.Equal(expected, Text(model.Current));
        Assert.Equal(expected, Text(select.Value));
        Assert.Equal(1, model.Sets);
        Assert.Equal(expected, Text(Assert.IsType<object?[]>(Assert.Single(changes))));
    }

    [AvaloniaTheory]
    [InlineData(SelectInterface.Alert)]
    [InlineData(SelectInterface.Popover)]
    [InlineData(SelectInterface.Modal)]
    public void Select_Writes_Back_From_Each_Interface_And_Again(SelectInterface kind)
    {
        using var stage = new Stage();
        var start = new List<string> { "apple" };
        var model = new Model<List<string>>(start);
        var changes = new List<object?>();
        var select = Select(stage, model, true, kind, changes);

        Choose(stage, select, 3);
        Assert.Equal(["apple", "grape"], model.Values);

        // A new list, as Ionic's is a new array: the app's own isn't touched.
        Assert.Equal(["apple"], start);

        // The binding is still there, both ways.
        model.Values = ["banana"];
        Assert.Equal("Banana", select.DisplayText);
        Assert.Single(changes);
    }

    [AvaloniaFact]
    public void Select_Writes_An_Empty_List_When_The_Last_Is_Unchecked()
    {
        using var stage = new Stage();
        var model = new Model<List<string>>(["apple"]);
        var changes = new List<object?>();
        Choose(stage, Select(stage, model, true, SelectInterface.Alert, changes), 0);
        Assert.Empty(model.Values);
        Assert.Equal(1, model.Sets);
        Assert.Single(changes);
    }

    [AvaloniaFact]
    public void Select_With_A_Model_That_Copies_Writes_Once_And_Raises_Once()
    {
        using var stage = new Stage();
        var model = new Model<List<string>>(["apple"]) { Copy = list => [.. list] };
        var changes = new List<object?>();
        var select = Select(stage, model, true, SelectInterface.Alert, changes);
        Choose(stage, select, 3);
        Assert.Equal(["apple", "grape"], model.Values);
        Assert.Equal(1, model.Sets);
        Assert.Single(changes);
    }

    /// <summary>
    /// A known gap, in the README: nothing says what list a null property takes, and a list type that isn't one of those copied
    /// isn't made. The model keeps what it had, and nothing throws.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("null List<string>")]
    [InlineData("null ObservableCollection<string>")]
    [InlineData("ImmutableList<string>")]
    public void Select_Leaves_A_Model_It_Has_No_List_For(string type)
    {
        using var stage = new Stage();
        var model = ModelOf(type, "apple");
        var before = model.Current;
        var changes = new List<object?>();
        var select = Select(stage, model, true, SelectInterface.Alert, changes);
        Choose(stage, select, 3);
        Assert.Same(before, model.Current);
        Assert.Equal(With(type, "apple", "grape"), Text(select.Value));
        Assert.Single(changes);
    }

    private sealed record Topping(int Id);

    private enum Size
    {
        Small,
        Large,
    }

    /// <summary>The options' own values, which needn't be strings.</summary>
    [AvaloniaFact]
    public void Select_Writes_Back_Values_Of_Any_Type_In_An_Array_And_Numbers_In_A_List()
    {
        Topping one = new(1), two = new(2);
        Assert.Equal([one, two], Written<Topping[]>([one], one, two));
        Assert.Equal([Size.Small, Size.Large], Written<Size[]>([Size.Small], Size.Small, Size.Large));
        Assert.Equal([1, 2], Written<int[]>([1], 1, 2));
        Assert.Equal([1, null], Written<int?[]>([1], 1, null));
        Assert.Equal([1, 2], Written<List<int>>([1], 1, 2));
        Assert.Equal([1, 2], Written<ObservableCollection<int>>([1], 1, 2));
        Assert.Equal([1, 2], Written<IReadOnlyList<int>>([1], 1, 2));
        Assert.Equal([one, "two"], Written<List<object?>>([one], one, "two"));

        // A value the list can't hold: the array as it is, which the model doesn't take.
        Assert.Equal([1], Written<int[]>([1], 1, null));
        Assert.Equal([1], Written<List<int>>([1], 1, null));
        Assert.Equal(["a"], Written<List<string>>(["a"], "a", 2));

        static T Written<T>(T start, params object?[] values)
        {
            var model = new Model<T>(start);
            var select = new AvonicSelect { Multiple = true };
            select.Bind(AvonicSelect.ValueProperty, model.Binding(true));
            select.SetValueFromUser(values);
            Assert.Equal(values, ((IEnumerable)select.Value!).Cast<object?>());
            return model.Values;
        }
    }

    /// <summary>
    /// A choice the model can't take leaves the select showing it, but not writing the wrong list from then on: the type is the
    /// model's last, not that of what the user chose.
    /// </summary>
    [AvaloniaFact]
    public void Select_Writes_Again_After_A_Choice_The_Model_Could_Not_Take()
    {
        var model = new Model<int[]>([1]);
        var select = new AvonicSelect { Multiple = true };
        select.Bind(AvonicSelect.ValueProperty, model.Binding(true));

        select.SetValueFromUser(new object?[] { 1, "None" });
        Assert.Equal([1], model.Values);
        select.SetValueFromUser(new object?[] { 1, 2 });
        Assert.Equal([1, 2], model.Values);
    }

    /// <summary>A null property took a <c>string[]</c>, so it takes the empty one after it too.</summary>
    [AvaloniaFact]
    public void Select_Clears_A_Model_That_Started_Null()
    {
        var model = new Model<string[]?>(null);
        var select = new AvonicSelect { Multiple = true };
        select.Bind(AvonicSelect.ValueProperty, model.Binding(true));

        select.SetValueFromUser(new object?[] { "apple" });
        Assert.Equal(["apple"], model.Values!);
        select.SetValueFromUser(Array.Empty<object?>());
        Assert.Empty(model.Values!);
    }

    /// <summary>A list the control wrote, that the app gives again after another value, is the app's.</summary>
    [AvaloniaFact]
    public void Select_Knows_Its_Own_List_When_The_Model_Comes_Back()
    {
        var model = new Model<List<string>>(["a"]);
        var select = new AvonicSelect { Multiple = true, DataContext = model };
        select.Bind(AvonicSelect.ValueProperty, new Binding(nameof(model.Values)) { Mode = BindingMode.TwoWay });
        select.SetValueFromUser(new object?[] { "a", "b" });
        Assert.Equal(["a", "b"], model.Values);

        select.DataContext = null;
        Assert.Null(select.Value);
        select.DataContext = model;
        select.SetValueFromUser(new object?[] { "b" });
        Assert.Equal(["b"], model.Values);
    }

    /// <summary>The model's list is what the app last gave, so another view model's own type is written after a change of model.</summary>
    [AvaloniaFact]
    public void Select_Follows_The_Type_The_App_Gives_Next()
    {
        var select = new AvonicSelect { Multiple = true, Value = new List<string> { "a" } };
        select.SetValueFromUser(new object?[] { "a", "b" });
        Assert.IsType<List<string>>(select.Value);

        select.Value = new ObservableCollection<string> { "a" };
        select.SetValueFromUser(new object?[] { "a", "b" });
        Assert.IsType<ObservableCollection<string>>(select.Value);

        select.Value = null;
        select.SetValueFromUser(new object?[] { "a", "b" });
        Assert.IsType<string[]>(select.Value);
    }

    [AvaloniaFact]
    public void Select_Without_Multiple_Has_The_Options_Own_Value_Even_An_Array()
    {
        var value = new object?[] { "a", "b" };
        var select = new AvonicSelect { Value = new List<string> { "c" } };
        select.SetValueFromUser(value);
        Assert.Same(value, select.Value);
    }

    // ── ion-accordion-group ─────────────────────────────────────────────────────────────────

    private static AvonicAccordion Accordion(string value) => new()
    {
        Value = value,
        HeaderContent = new AvonicItem { Content = new AvonicLabel { Content = value } },
        ContentContent = new Border { Height = 51 },
    };

    private static void Tap(Scene scene, AvonicAccordion accordion)
    {
        scene.Window.UpdateLayout();
        scene.Window.CaptureRenderedFrame();
        var header = accordion.GetVisualDescendants().OfType<ContentPresenter>().First(c => c.Name == "PART_Header");
        var point = header.TranslatePoint(new Point(header.Bounds.Width / 2, header.Bounds.Height / 2), scene.Window)!.Value;
        scene.Window.MouseDown(point, MouseButton.Left, RawInputModifiers.None);
        scene.Window.MouseUp(point, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [MemberData(nameof(CopiedTypes))]
    public void Accordion_Group_Writes_Back_The_Models_Type(string type, bool compiled)
    {
        AvonicAccordion a = Accordion("a"), b = Accordion("b");
        var model = ModelOf(type, "a");
        var group = new AvonicAccordionGroup { Multiple = true, Items = { a, b } };
        group.Bind(AvonicAccordionGroup.ValueProperty, model.Binding(compiled));
        var changes = new List<object?>();
        group.IonChange += (_, e) => changes.Add(e.Value);
        using var scene = new Scene(new StackPanel { Children = { group } });
        Dispatcher.UIThread.RunJobs();
        using var clock = new TestClock();

        Tap(scene, b);
        clock.At(1000);

        var expected = With(type, "a", "b");
        Assert.Equal(expected, Text(model.Current));
        Assert.Equal(expected, Text(group.Value));
        Assert.Equal(1, model.Sets);
        Assert.Equal(expected, Text(Assert.IsType<string[]>(Assert.Single(changes))));
    }

    [AvaloniaFact]
    public void Accordion_Group_Writes_The_Type_The_App_Gave_After_A_Null()
    {
        var group = new AvonicAccordionGroup { Multiple = true, Value = new List<string> { "a" } };
        group.RequestAccordionToggle("b", true);
        Assert.Equal(["a", "b"], Assert.IsType<List<string>>(group.Value));

        group.Value = null;
        group.RequestAccordionToggle("b", true);
        Assert.Equal(["b"], Assert.IsType<string[]>(group.Value));
    }

    /// <summary>The group reads any list as strings, so numbers open accordions, and closing the last must not throw.</summary>
    [AvaloniaFact]
    public void Accordion_Group_Closes_The_Last_Of_A_List_Of_Numbers()
    {
        var model = new Model<int[]>([1]);
        var group = new AvonicAccordionGroup { Multiple = true };
        group.Bind(AvonicAccordionGroup.ValueProperty, model.Binding(true));
        group.RequestAccordionToggle("1", false);
        Assert.Empty(model.Values);
    }

    // ── ion-datetime ────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [MemberData(nameof(ConvertedTypes))]
    public void Datetime_Writes_Back_The_Models_Type(string type, bool compiled) => Run((scene, clock) =>
    {
        var model = ModelOf(type, "2023-06-05");
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Multiple = true };
        datetime.Bind(AvonicDatetime.ValueProperty, model.Binding(compiled));
        var changes = new List<string>();
        datetime.IonChange += (_, e) => changes.Add(e.Value.ToString()!);
        Show(scene, clock, datetime);

        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        var day = datetime.CalendarMonths!.Months[1].Days.First(d => d.IsVisible && !d.IsPadding && !d.IsAdjacent && d.Parts.Day == 9);
        AvonicPickerColumnTests.Click(scene, Box(day, scene.Window).Center);

        var expected = With(type, "2023-06-05", "2023-06-09");
        Assert.Equal(expected, model.Current is DatetimeValue value ? $"[{value}]" : Text(model.Current));
        Assert.Equal(expected, $"[{datetime.Value}]");
        Assert.Equal(1, model.Sets);
        Assert.Equal([expected.Trim('[', ']')], changes);
    });

    [AvaloniaFact]
    public void Datetime_Writes_One_Value_To_A_List_And_A_List_To_A_String()
    {
        // One value, with no multiple: a list of it. A string can't hold a list, but keeps Ionic's formatValue.
        Assert.Equal(["2023-06-05"], Written(new Model<List<string>>([]), "2023-06-05"));
        Assert.Equal(["2023-06-05"], Written(new Model<string[]>([]), "2023-06-05"));
        Assert.Equal("2023-06-05", Written(new Model<string>(""), "2023-06-05"));
        Assert.Equal("2023-06-05,2023-06-09", Written(new Model<string>(""), new[] { "2023-06-05", "2023-06-09" }));
        Assert.Null(Written(new Model<string[]?>(["2023-06-05"]), null));

        static T Written<T>(Model<T> model, DatetimeValue? value)
        {
            var datetime = new AvonicDatetime();
            datetime.Bind(AvonicDatetime.ValueProperty, model.Binding(true));
            datetime.SetCurrentValue(AvonicDatetime.ValueProperty, value);
            Assert.Equal(value?.ToString(), datetime.Value?.ToString());
            return model.Values;
        }
    }

    /// <summary>
    /// Avalonia writes a converted value back whenever the target changes, by the app's own change of the model too, unless it's the
    /// same instance: the app's list is kept, not replaced by a copy with none of its <c>CollectionChanged</c> handlers.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Datetime_Leaves_A_List_The_App_Sets(bool compiled)
    {
        var model = new Model<ObservableCollection<string>>(["2023-06-05"]);
        var datetime = new AvonicDatetime { Multiple = true };
        datetime.Bind(AvonicDatetime.ValueProperty, model.Binding(compiled));

        var loaded = new ObservableCollection<string> { "2023-06-05", "2023-06-09" };
        model.Values = loaded;
        Assert.Equal("2023-06-05,2023-06-09", datetime.Value.ToString());
        Assert.Same(loaded, model.Values);
        Assert.Equal(1, model.Sets);

        // The user's choice is still a new list.
        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, new[] { "2023-06-12" });
        Assert.Equal(["2023-06-12"], model.Values);
        Assert.Equal(2, loaded.Count);
        Assert.Equal(2, model.Sets);
    }

    /// <summary>A value read in code is a copy: set on another datetime, its view model gets a list of its own.</summary>
    [AvaloniaFact]
    public void Datetime_Values_Copied_In_Code_Do_Not_Share_The_App_List()
    {
        var model = new Model<List<string>>(["2023-06-05"]);
        var draft = new Model<List<string>>([]);
        AvonicDatetime datetime = new() { Multiple = true }, editor = new() { Multiple = true };
        datetime.Bind(AvonicDatetime.ValueProperty, model.Binding(true));
        editor.Bind(AvonicDatetime.ValueProperty, draft.Binding(true));

        editor.Value = datetime.Value;
        Assert.Equal(["2023-06-05"], draft.Values);
        Assert.NotSame(model.Values, draft.Values);
    }

    /// <summary>The converter's own string, which a binding doesn't ask for: Avalonia calls <c>ToString()</c> itself.</summary>
    [Fact]
    public void Datetime_Converts_A_List_To_A_Joined_String() =>
        Assert.Equal("2023-06-05,2023-06-09",
            TypeDescriptor.GetConverter(typeof(DatetimeValue)).ConvertTo(new DatetimeValue(["2023-06-05", "2023-06-09"]), typeof(string)));

    [Fact]
    public void Datetime_Converts_To_No_Other_Type()
    {
        var converter = TypeDescriptor.GetConverter(typeof(DatetimeValue));
        Assert.False(converter.CanConvertTo(typeof(object)));
        Assert.False(converter.CanConvertTo(typeof(ICloneable)));
        Assert.False(converter.CanConvertTo(typeof(List<int>)));
        Assert.False(converter.CanConvertTo(typeof(ImmutableList<string>)));
    }
}
