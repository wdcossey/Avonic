using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A binding's validation errors on the form controls whose Ionic component has no invalid look and no error text (#379): the
/// control takes the errors, an app can style <c>:error</c>, and a screen reader gets the text. The searchbar's look, Avonic's own
/// (#454), is in <see cref="AvonicSearchbarErrorTests"/>. X01 to X12 in "Validation errors:
/// the other form controls" in docs/components/ion-input/PLAN.md. An extension: Ionic has none of it.
/// </summary>
public class ValueControlValidationTests
{
    // ── Fixtures ─────────────────────────────────────────────────────────────────────────────

    private const string Searchbar = "ion-searchbar";
    private const string Range = "ion-range";
    private const string Segment = "ion-segment";
    private const string Datetime = "ion-datetime";
    private const string PickerColumn = "ion-picker-column";

    private sealed class Model : INotifyDataErrorInfo, INotifyPropertyChanged
    {
        private object?[] _errors = [];
        private string? _text;
        private int _number;

        /// <summary>The errors a setter gives itself, if any, from the value.</summary>
        public Func<object?, object?[]>? Validate { get; init; }

        /// <summary>What a setter does first, such as throw.</summary>
        public Action<object?>? Check { get; init; }

        public string? Text
        {
            get => _text;
            set => Set(nameof(Text), ref _text, value);
        }

        public int Number
        {
            get => _number;
            set => Set(nameof(Number), ref _number, value);
        }

        public int? Unanswered { get; set; }

        public bool HasErrors => _errors.Length > 0;

        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public event PropertyChangedEventHandler? PropertyChanged;

        public void SetErrors(params object?[] errors)
        {
            _errors = errors;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Text)));
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Number)));
        }

        public IEnumerable GetErrors(string? propertyName) => _errors;

        private void Set<T>(string property, ref T field, T value)
        {
            Check?.Invoke(value);
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
            if (Validate is not null)
            {
                SetErrors(Validate(value));
            }
        }
    }

    /// <summary>One of the controls, by what they share: its value, one the model takes and one it rejects.</summary>
    private sealed class Field
    {
        public Field(string tag)
        {
            Host = tag switch
            {
                Searchbar => new AvonicSearchbar(),
                Range => new AvonicRange { Label = "Volume", DualKnobs = false },
                Segment => new AvonicSegment
                {
                    Items = { new AvonicSegmentButton { Value = "a", Items = { "A" } }, new AvonicSegmentButton { Value = "b", Items = { "B" } } },
                },
                Datetime => new AvonicDatetime { Presentation = DatetimePresentation.Date },
                _ => new AvonicPickerColumn
                {
                    Height = 200,
                    Items = { new AvonicPickerColumnOption { Value = "a", Content = "A" }, new AvonicPickerColumnOption { Value = "b", Content = "B" } },
                },
            };
            (Good, Bad) = tag switch
            {
                Range => ((object)10, (object)90),
                Datetime => ("2026-12-01", "2026-12-24"),
                _ => ("a", "b"),
            };
        }

        public TemplatedControl Host { get; }

        public object Good { get; }

        public object Bad { get; }

        public AvaloniaProperty ValueProperty =>
            AvaloniaPropertyRegistry.Instance.GetRegistered(Host).First(property => property.Name == "Value" && property.OwnerType == Host.GetType());

        /// <summary>The value as the model has it.</summary>
        public object? Value => Host.GetValue(ValueProperty) switch
        {
            RangeValue range => int.Parse(range.ToString(), System.Globalization.CultureInfo.InvariantCulture),
            DatetimeValue datetime => datetime.ToString(),
            var value => value,
        };

        /// <summary>It says what it does with no error: nothing, or the native field's placeholder, Avalonia's last resort.</summary>
        public void AssertSaysNoError() => Assert.Equal(Host is AvonicSearchbar ? "Search" : "", HelpText ?? "");

        /// <summary>What a screen reader reads the text from: the searchbar's native field, the range's knob, or the control.</summary>
        public Control Read => Host switch
        {
            AvonicSearchbar searchbar => searchbar.GetInputElement()!,
            AvonicRange => Host.GetVisualDescendants().OfType<RangeKnobHandle>().First(knob => knob.Knob == RangeKnob.A),
            _ => Host,
        };

        public string? HelpText => HelpTextOf(Read);

        public Field Bind(object source)
        {
            // A binding holds its source weakly, so the control holds it.
            Host.Tag = source;
            Host.Bind(ValueProperty, new Binding(Host is AvonicRange ? nameof(Model.Number) : nameof(Model.Text)) { Source = source });
            return this;
        }

        public Model Fill(Model model)
        {
            Set(model, Good);
            return model;
        }

        public static void Set(Model model, object value)
        {
            if (value is int number)
            {
                model.Number = number;
            }
            else
            {
                model.Text = (string)value;
            }
        }

        /// <summary>The value set as the controls set it for the user, which keeps the binding.</summary>
        public void Choose(object value)
        {
            object typed = Host switch
            {
                AvonicRange => new RangeValue((int)value),
                AvonicDatetime => (DatetimeValue)(string)value,
                _ => value,
            };
            Host.SetCurrentValue(ValueProperty, typed);
            Settle();
        }
    }

    public static TheoryData<string> Tags => [Searchbar, Range, Segment, Datetime, PickerColumn];

    /// <summary>Those whose theme gives an error no look either.</summary>
    public static TheoryData<string> TagsWithNoLook => [Range, Segment, Datetime, PickerColumn];

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private static string? HelpTextOf(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetHelpText();

    private static List<object?> HelpTexts(Control control)
    {
        var raised = new List<object?>();
        ControlAutomationPeer.CreatePeerForElement(control).PropertyChanged += (_, e) =>
        {
            if (e.Property == AutomationElementIdentifiers.HelpTextProperty)
            {
                raised.Add(e.NewValue);
            }
        };
        return raised;
    }

    // ── The errors a binding gives ───────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X01_A_Models_Error_Is_On_The_Control_At_Once_And_A_Screen_Reader_Has_Its_Text(string tag)
    {
        var field = new Field(tag);
        var model = field.Fill(new Model());
        model.SetErrors("Not that");
        field.Bind(model);
        using var scene = new Scene(field.Host);
        Assert.Contains(":error", field.Host.Classes);
        Assert.Equal("Not that", field.HelpText);

        var raised = HelpTexts(field.Read);
        model.SetErrors("Nor that");
        Assert.Equal("Nor that", field.HelpText);
        model.SetErrors();
        Assert.DoesNotContain(":error", field.Host.Classes);
        field.AssertSaysNoError();
        Assert.Equal(["Nor that", ""], raised.Select(text => text ?? ""));
    }

    /// <summary>Avalonia sets the raw errors, and then the converted ones: what the app rewords or drops isn't said in between.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X01_What_An_Error_Converter_Rewords_Or_Drops_Is_Never_Said(string tag)
    {
        var field = new Field(tag);
        DataValidationErrors.SetErrorConverter(field.Host, error => error is TimeoutException ? null! : $"Reworded {error}");
        using var scene = new Scene(field.Host);
        var raised = HelpTexts(field.Read);
        DataValidationErrors.SetErrors(field.Host, ["one"]);
        DataValidationErrors.SetErrors(field.Host, ["two"]);
        DataValidationErrors.SetErrors(field.Host, [new TimeoutException("The server's address")]);
        Assert.Equal(["Reworded one", "Reworded two", ""], raised.Select(text => text ?? ""));
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X02_A_Value_The_Model_Rejects_Stays_With_Its_Error_And_One_It_Takes_Clears_It(string tag)
    {
        var field = new Field(tag);
        var model = field.Fill(new Model { Validate = value => Equals(value, field.Bad) ? ["Not that"] : [] });
        field.Bind(model);
        using var scene = new Scene(field.Host);
        Assert.Equal(field.Good, field.Value);

        field.Choose(field.Bad);
        Assert.Equal(field.Bad, field.Value);
        Assert.Equal("Not that", field.HelpText);
        field.Choose(field.Good);
        Assert.DoesNotContain(":error", field.Host.Classes);
        field.AssertSaysNoError();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X03_A_Setter_That_Throws_Gives_Its_Message_Not_Its_Stack_And_The_Value_Stays(string tag)
    {
        var field = new Field(tag);
        var model = field.Fill(new Model { Check = value => _ = Equals(value, field.Bad) ? throw new ArgumentException("Not today") : value });
        field.Bind(model);
        using var scene = new Scene(field.Host);
        field.Choose(field.Bad);
        Assert.Equal(field.Bad, field.Value);
        Assert.Equal(field.Good, field.Good is int ? model.Number : model.Text);
        Assert.Equal("Not today", field.HelpText);
        Assert.DoesNotContain("ArgumentException", HelpTextOf(field.Host) ?? "");
    }

    [AvaloniaTheory]
    [InlineData(Searchbar)]
    [InlineData(Segment)]
    [InlineData(Datetime)]
    [InlineData(PickerColumn)]
    public void X04_A_Value_That_Cant_Be_Converted_Gives_Avalonias_Text(string tag)
    {
        var field = new Field(tag);
        field.Host.Bind(field.ValueProperty, new Binding(nameof(Model.Number)) { Source = field.Host.Tag = new Model(), Mode = BindingMode.OneWayToSource });
        using var scene = new Scene(field.Host);
        field.Choose(field.Bad);
        Assert.Contains(":error", field.Host.Classes);
        Assert.StartsWith($"Could not convert '{field.Bad}'", field.HelpText);
        Assert.EndsWith("to System.Int32.", field.HelpText);
    }

    [AvaloniaFact]
    public void X04_A_Range_Bound_To_A_Null_Number_Has_An_Error_Unless_The_Binding_Says_What_It_Is()
    {
        var field = new Field(Range);
        var model = new Model();
        using var bound = field.Host.Bind(field.ValueProperty, new Binding(nameof(Model.Unanswered)) { Source = model });
        using var scene = new Scene(field.Host);
        Assert.StartsWith("Could not convert '(null)'", field.HelpText);

        bound.Dispose();
        field.Host.Bind(field.ValueProperty, new Binding(nameof(Model.Unanswered)) { Source = model, TargetNullValue = new RangeValue(5) });
        Assert.DoesNotContain(":error", field.Host.Classes);
        Assert.Equal(5, field.Value);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X05_Errors_With_No_Binding_Work_Too_And_The_First_With_A_Text_Is_Said(string tag)
    {
        var field = new Field(tag);
        using var scene = new Scene(field.Host);
        DataValidationErrors.SetErrors(field.Host, ["", new InvalidOperationException("Server says no"), "Another"]);
        Assert.Equal("Server says no", field.HelpText);
        DataValidationErrors.ClearErrors(field.Host);
        Assert.DoesNotContain(":error", field.Host.Classes);
    }

    // ── Where ────────────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void X06_The_Error_Is_On_The_Control_Alone(string tag) => InstalledTheme.Run(_ =>
    {
        var field = new Field(tag);
        var model = field.Fill(new Model());
        model.SetErrors("Not that");
        field.Bind(model);
        var item = new AvonicItem { Content = field.Host };
        using var scene = new Scene(item, 390, 700);
        var others = scene.Window.GetVisualDescendants().OfType<Control>().Where(control => control != field.Host).ToList();
        Assert.DoesNotContain(others, DataValidationErrors.GetHasErrors);
        Assert.DoesNotContain(others, control => control.Classes.Contains(":error"));

        // And one thing says it: a button of a segment, or the group around the native field, doesn't repeat it.
        Assert.Equal([field.Read], scene.Window.GetVisualDescendants().OfType<Control>().Where(control => control is not RangeKnobHandle { Knob: RangeKnob.B })
            .Where(control => HelpTextOf(control)?.Contains("Not that") == true));
    });

    [AvaloniaFact]
    public void X07_Both_Of_A_Ranges_Knobs_Say_It()
    {
        var range = new AvonicRange { DualKnobs = true, Value = new RangeValue(10, 40) };
        using var scene = new Scene(range);
        DataValidationErrors.SetErrors(range, ["Too close"]);
        var knobs = range.GetVisualDescendants().OfType<RangeKnobHandle>().ToList();
        Assert.Equal(2, knobs.Count);
        Assert.All(knobs, knob => Assert.Equal("Too close", HelpTextOf(knob)));

        // A knob's own, the app's, comes first.
        AutomationProperties.SetHelpText(knobs[0], "Lowest");
        Assert.Equal(["Lowest", "Too close"], knobs.Select(HelpTextOf));
    }

    [AvaloniaTheory]
    [InlineData(Segment)]
    [InlineData(Datetime)]
    [InlineData(PickerColumn)]
    public void X08_The_Apps_Help_Text_Comes_First_And_A_Tip_Last(string tag)
    {
        var field = new Field(tag);
        ToolTip.SetTip(field.Host, "Tip");
        using var scene = new Scene(field.Host);
        DataValidationErrors.SetErrors(field.Host, ["Not that"]);
        Assert.Equal("Not that", field.HelpText);
        AutomationProperties.SetHelpText(field.Host, "Mine");
        Assert.Equal("Mine", field.HelpText);
        AutomationProperties.SetHelpText(field.Host, null);
        DataValidationErrors.ClearErrors(field.Host);
        Assert.Equal("Tip", field.HelpText);
    }

    [AvaloniaTheory]
    [InlineData(Range)]
    [InlineData(Segment)]
    [InlineData(Datetime)]
    [InlineData(PickerColumn)]
    public void X08_Nothing_Is_Told_While_The_Apps_Help_Text_Comes_First(string tag)
    {
        var field = new Field(tag);
        using var scene = new Scene(field.Host);
        AutomationProperties.SetHelpText(field.Read, "Mine");
        var raised = HelpTexts(field.Read);
        DataValidationErrors.SetErrors(field.Host, ["Not that"]);
        DataValidationErrors.ClearErrors(field.Host);
        Assert.Empty(raised);
        Assert.Equal("Mine", field.HelpText);
    }

    // ── The searchbar's native field ─────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void X09_A_Password_Searchbars_Failed_Conversion_Isnt_Said_Or_Its_Type_Change_Missed()
    {
        var searchbar = new AvonicSearchbar { Type = SearchbarType.Password };
        searchbar.Bind(AvonicSearchbar.ValueProperty, new Binding(nameof(Model.Number)) { Source = searchbar.Tag = new Model() });
        using var scene = new Scene(searchbar);
        searchbar.SetCurrentValue(AvonicSearchbar.ValueProperty, "hunter2");
        Settle();
        Assert.Contains(":error", searchbar.Classes);
        Assert.Equal("Search", HelpTextOf(searchbar.GetInputElement()!));
        Assert.True(string.IsNullOrEmpty(HelpTextOf(searchbar)));

        // A model's own words are said.
        DataValidationErrors.SetErrors(searchbar, ["Too short"]);
        Assert.Equal("Too short", HelpTextOf(searchbar.GetInputElement()!));

        searchbar.SetCurrentValue(AvonicSearchbar.ValueProperty, "hunter3");
        Settle();
        searchbar.Type = SearchbarType.Search;
        Assert.Contains("hunter3", HelpTextOf(searchbar.GetInputElement()!));
        searchbar.Type = SearchbarType.Password;
        Assert.Equal("Search", HelpTextOf(searchbar.GetInputElement()!));
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void X10_An_Apps_Style_For_The_Native_Field_Wins_Over_The_Error(bool atOpen)
    {
        var searchbar = new AvonicSearchbar();
        if (atOpen)
        {
            DataValidationErrors.SetErrors(searchbar, ["Not that"]);
        }

        var page = new Border { Child = searchbar };
        page.Styles.Add(new Style(x => x.OfType<AvonicSearchbar>().Template().OfType<TextBox>())
        {
            Setters = { new Setter(AutomationProperties.HelpTextProperty, "Mine") },
        });
        using var scene = new Scene(page);
        DataValidationErrors.SetErrors(searchbar, ["Nor that"]);
        Assert.Equal("Mine", HelpTextOf(searchbar.GetInputElement()!));
    }

    [AvaloniaFact]
    public void X10_A_Style_The_App_Adds_While_Theres_An_Error_Wins()
    {
        var searchbar = new AvonicSearchbar();
        using var scene = new Scene(searchbar);
        DataValidationErrors.SetErrors(searchbar, ["Not that"]);
        scene.Window.Styles.Add(new Style(x => x.OfType<AvonicSearchbar>().Template().OfType<TextBox>())
        {
            Setters = { new Setter(AutomationProperties.HelpTextProperty, "Mine") },
        });
        Settle();
        Assert.Equal("Mine", HelpTextOf(searchbar.GetInputElement()!));
    }

    /// <summary>Whichever comes first, the error or the app's style: the style wins while it applies, and then the error is said.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void X10_An_Apps_Passing_Style_For_The_Native_Field_Wins_While_It_Applies(bool errorFirst)
    {
        var searchbar = new AvonicSearchbar();
        var page = new Border { Child = searchbar };
        page.Styles.Add(new Style(x => x.OfType<AvonicSearchbar>().Template().OfType<TextBox>().Class(":focus"))
        {
            Setters = { new Setter(AutomationProperties.HelpTextProperty, "Mine") },
        });
        var other = new Button();
        using var scene = new Scene(new StackPanel { Children = { page, other } });
        var native = searchbar.GetInputElement()!;
        if (errorFirst)
        {
            DataValidationErrors.SetErrors(searchbar, ["Not that"]);
            Assert.Equal("Not that", HelpTextOf(native));
        }

        native.Focus();
        DataValidationErrors.SetErrors(searchbar, ["Not that"]);
        Assert.Equal("Mine", HelpTextOf(native));
        other.Focus();
        Settle();
        Assert.False(native.IsFocused);
        Assert.Equal("Not that", HelpTextOf(native));
        DataValidationErrors.ClearErrors(searchbar);
        Assert.Equal("Search", HelpTextOf(native));
    }

    // ── No look of its own ───────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [MemberData(nameof(TagsWithNoLook))]
    public void X11_The_Theme_Gives_No_Look_And_An_App_Can(string tag) => InstalledTheme.Run(_ =>
    {
        var field = new Field(tag);
        field.Host.SetValue(field.ValueProperty, field.Host switch
        {
            AvonicRange => new RangeValue((int)field.Good),
            AvonicDatetime => (DatetimeValue)(string)field.Good,
            _ => field.Good,
        });
        using var clock = new TestClock();
        using var scene = new Scene(new Border { Child = field.Host, Padding = new Thickness(10) }, 390, 500);
        clock.At(1000);
        Settle();
        using var before = Frame(scene.Window);
        DataValidationErrors.SetErrors(field.Host, ["Not that"]);
        clock.At(2000);
        Settle();
        using var after = Frame(scene.Window);
        Frames.AssertSameFrame(before, after);

        scene.Window.Styles.Add(new Style(x => x.Is<TemplatedControl>().Class(":error")) { Setters = { new Setter(Visual.OpacityProperty, 0.5) } });
        Settle();
        Assert.Equal(0.5, field.Host.Opacity);
    });

    // ── The datetime in its button's overlay ─────────────────────────────────────────────────

    [AvaloniaFact]
    public void X12_A_Datetimes_Error_Isnt_On_Its_Wheels()
    {
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Time, Value = "2026-12-24T10:30" };
        using var scene = new Scene(datetime, 390, 500);
        DataValidationErrors.SetErrors(datetime, ["Closed then"]);
        Settle();
        var columns = datetime.GetVisualDescendants().OfType<AvonicPickerColumn>().ToList();
        Assert.NotEmpty(columns);
        Assert.All(columns, column => Assert.False(DataValidationErrors.GetHasErrors(column)));
        Assert.All(columns, column => Assert.True(string.IsNullOrEmpty(HelpTextOf(column))));
        Assert.Equal("Closed then", HelpTextOf(datetime));
    }

    private static WriteableBitmap Frame(Window window) => window.CaptureRenderedFrame() ?? throw new InvalidOperationException("no frame");
}
