using System.Collections;
using System.ComponentModel;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using Stage = Avonic.Components.Tests.Controls.AvonicPopoverTests.Stage;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A binding's validation errors on the form controls whose Ionic component has an invalid look (#379): W01 to W18 in "Validation
/// errors: the other form controls" in docs/components/ion-input/PLAN.md. The input's and the textarea's are
/// <see cref="TextFieldValidationTests"/>. An extension: Ionic has only the app's <c>ion-touched</c> and <c>ion-invalid</c>.
/// </summary>
public class FormControlValidationTests
{
    // ── Fixtures ─────────────────────────────────────────────────────────────────────────────

    private const string Checkbox = "ion-checkbox";
    private const string Toggle = "ion-toggle";
    private const string RadioGroup = "ion-radio-group";
    private const string Select = "ion-select";
    private const string OneTimeCode = "ion-input-otp";

    private sealed class Model : INotifyDataErrorInfo, INotifyPropertyChanged
    {
        private readonly Dictionary<string, object?[]> _errors = [];
        private bool _flag = true;
        private string? _choice = "a";
        private List<string> _choices = [];

        /// <summary>The errors a setter gives itself, if any, from the value.</summary>
        public Func<object?, object?[]>? Validate { get; init; }

        public bool Flag
        {
            get => _flag;
            set => Set(nameof(Flag), ref _flag, value);
        }

        public string? Choice
        {
            get => _choice;
            set => Set(nameof(Choice), ref _choice, value);
        }

        public List<string> Choices
        {
            get => _choices;
            set => Set(nameof(Choices), ref _choices, value);
        }

        public bool PickyFlag
        {
            get => _flag;
            set => _flag = value ? value : throw new ArgumentException("Leave it on");
        }

        public string? PickyChoice
        {
            get => _choice;
            set => _choice = value == "a" ? value : throw new ArgumentException("Only a");
        }

        public bool? Unanswered { get; set; }

        public int Number { get; set; } = 1;

        public bool HasErrors => _errors.Values.Any(errors => errors.Length > 0);

        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public event PropertyChangedEventHandler? PropertyChanged;

        public void SetErrors(params object?[] errors)
        {
            foreach (var property in new[] { nameof(Flag), nameof(Choice) })
            {
                SetErrorsOf(property, errors);
            }
        }

        public IEnumerable GetErrors(string? propertyName) => _errors.GetValueOrDefault(propertyName ?? "", []);

        private void SetErrorsOf(string property, object?[] errors)
        {
            _errors[property] = errors;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(property));
        }

        private void Set<T>(string property, ref T field, T value)
        {
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
            if (Validate is not null)
            {
                SetErrorsOf(property, Validate(value));
            }
        }
    }

    /// <summary>One of the controls, by what they share: a value the model takes, one it rejects, and the two texts.</summary>
    private sealed class Field
    {
        public Field(string tag)
        {
            Host = tag switch
            {
                Checkbox => new AvonicCheckbox { Content = "Label" },
                Toggle => new AvonicToggle { Content = "Label" },
                RadioGroup => new AvonicRadioGroup { Items = { Radio("a"), Radio("b") } },
                _ => new AvonicSelect
                {
                    Label = "Label",
                    Items = { new AvonicSelectOption { Value = "a", Content = "A" }, new AvonicSelectOption { Value = "b", Content = "B" } },
                },
            };
        }

        public TemplatedControl Host { get; }

        public bool IsFlag => Host is AvonicCheckbox or AvonicToggle;

        public object Good => IsFlag ? true : "a";

        public object Bad => IsFlag ? false : "b";

        public AvaloniaProperty ValueProperty => Property("Checked", "Value");

        public string? ErrorText
        {
            set => Host.SetValue(Property("ErrorText"), value);
        }

        public string? HelperText
        {
            set => Host.SetValue(Property("HelperText"), value);
        }

        /// <summary>The error text on the screen, or null when none is.</summary>
        public string? OnScreen => Shown("PART_ErrorText");

        /// <summary>The helper text on the screen, or null when none is.</summary>
        public string? HelperOnScreen => Shown("PART_HelperText");

        public AutomationPeer Peer => ControlAutomationPeer.CreatePeerForElement(Host);

        public string? HelpText => Peer.GetHelpText();

        /// <summary>Binds the value to the model's property: the flag's or the choice's.</summary>
        public Field Bind(object source, string flag = nameof(Model.Flag), string choice = nameof(Model.Choice))
        {
            // A binding holds its source weakly, so the control holds it.
            Host.Tag = source;
            Host.Bind(ValueProperty, new Binding(IsFlag ? flag : choice) { Source = source });
            return this;
        }

        /// <summary>The user makes the choice, by a tap on what makes it, but in the select, whose interface has its own test.</summary>
        public void Choose(object value)
        {
            if (Host is AvonicSelect select)
            {
                select.SetValueFromUser(value);
            }
            else
            {
                Control target = Host is AvonicRadioGroup
                    ? Host.GetVisualDescendants().OfType<AvonicRadio>().Single(radio => Equals(radio.Value, value))
                    : Host;
                var window = (Window)TopLevel.GetTopLevel(Host)!;
                var at = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), window)!.Value;
                window.MouseDown(at, MouseButton.Left);
                window.MouseUp(at, MouseButton.Left);
            }

            Settle();
        }

        /// <summary>What the control shows as its value, whatever the model has.</summary>
        public void AssertShows(object value)
        {
            Assert.Equal(value, Host.GetValue(ValueProperty));
            switch (Host)
            {
                case AvonicSelect select:
                    Assert.Equal(((string)value).ToUpperInvariant(), select.DisplayText);
                    break;
                case AvonicRadioGroup:
                    Assert.Equal(value, Assert.Single(Host.GetVisualDescendants().OfType<AvonicRadio>(), radio => radio.Classes.Contains(":checked")).Value);
                    break;
                default:
                    Assert.Equal(value, Host.Classes.Contains(":checked"));
                    break;
            }
        }

        public void AssertNoError()
        {
            Assert.False(DataValidationErrors.GetHasErrors(Host));
            Assert.DoesNotContain(":error", Host.Classes);
            Assert.Null(OnScreen);
        }

        private AvaloniaProperty Property(params string[] names) =>
            AvaloniaPropertyRegistry.Instance.GetRegistered(Host).First(property => names.Contains(property.Name) && property.OwnerType == Host.GetType());

        private string? Shown(string name)
        {
            var text = Host.GetVisualDescendants().OfType<TextBlock>().First(block => block.Name == name);
            return text.IsEffectivelyVisible ? text.Text ?? "" : null;
        }

        private static AvonicRadio Radio(string value) => new() { Value = value, Content = value };
    }

    public static TheoryData<string> Tags => [Checkbox, Toggle, RadioGroup, Select];

    /// <summary>Each control, with the components' own template and with the theme's.</summary>
    public static TheoryData<string, bool> TagsAndThemes()
    {
        var all = new TheoryData<string, bool>();
        foreach (var tag in new[] { Checkbox, Toggle, RadioGroup, Select })
        {
            all.Add(tag, false);
            all.Add(tag, true);
        }

        return all;
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private static void InTheme(bool themed, Action test)
    {
        if (themed)
        {
            InstalledTheme.Run(_ => test());
        }
        else
        {
            test();
        }
    }

    private static StackPanel Page(params Control[] children)
    {
        var page = new StackPanel { [TextElement.FontSizeProperty] = 16.0 };
        page.Bind(TextElement.FontFamilyProperty, page.GetResourceObservable("Avonic.FontFamily"));
        page.Children.AddRange(children);
        return page;
    }

    private static List<object?> HelpTexts(AutomationPeer peer)
    {
        var raised = new List<object?>();
        peer.PropertyChanged += (_, e) =>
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
    [MemberData(nameof(TagsAndThemes))]
    public void W01_A_Models_Error_Shows_At_Once_Once_And_Is_The_Hint(string tag, bool themed) => InTheme(themed, () =>
    {
        var model = new Model();
        model.SetErrors("Not that");
        var field = new Field(tag) { HelperText = "Helper" }.Bind(model);
        using var scene = new Scene(Page(field.Host));

        // Nobody has touched it.
        Assert.Contains(":error", field.Host.Classes);
        Assert.Equal("Not that", field.OnScreen);
        Assert.Null(field.HelperOnScreen);
        Assert.Equal("Not that", field.HelpText);
        Assert.Single(field.Host.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Not that" && text.IsEffectivelyVisible);

        model.SetErrors();
        Settle();
        field.AssertNoError();
        Assert.Equal("Helper", field.HelperOnScreen);
        Assert.Equal("Helper", field.HelpText);
    });

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W02_A_Choice_The_Model_Rejects_Shows_Its_Error_And_Stays_And_One_It_Takes_Clears_It(string tag)
    {
        var field = new Field(tag);
        var model = new Model { Validate = value => Equals(value, field.Bad) ? ["Not that"] : [] };
        field.Bind(model);
        using var scene = new Scene(field.Host);
        field.AssertNoError();
        field.AssertShows(field.Good);

        field.Choose(field.Bad);
        Assert.Equal("Not that", field.OnScreen);
        Assert.Equal("Not that", field.HelpText);
        field.AssertShows(field.Bad);
        Assert.Equal(field.Bad, field.IsFlag ? model.Flag : model.Choice);

        field.Choose(field.Good);
        field.AssertNoError();
        Assert.True(string.IsNullOrEmpty(field.HelpText), field.HelpText);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W03_A_Setter_That_Throws_Shows_Its_Message_Not_Its_Stack_And_The_Choice_Stays(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(model, nameof(Model.PickyFlag), nameof(Model.PickyChoice));
        using var scene = new Scene(field.Host);
        var message = field.IsFlag ? "Leave it on" : "Only a";

        field.Choose(field.Bad);
        Assert.Equal(message, field.OnScreen);
        Assert.Equal(message, field.HelpText);

        // As a text field keeps what was typed: the control has the user's choice, and the model the last one it took.
        field.AssertShows(field.Bad);
        Assert.Equal(field.Good, field.IsFlag ? model.Flag : model.Choice);

        field.Choose(field.Good);
        field.AssertNoError();
        field.AssertShows(field.Good);
    }

    [AvaloniaTheory]
    [InlineData(RadioGroup)]
    [InlineData(Select)]
    public void W04_A_Choice_That_Doesnt_Convert_Shows_Avalonias_Text(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(model, choice: nameof(Model.Number));
        using var scene = new Scene(field.Host);
        field.AssertNoError();

        field.Choose("b");
        Assert.StartsWith("Could not convert 'b'", field.OnScreen);
        Assert.Equal(field.OnScreen, field.HelpText);
        field.AssertShows("b");
        Assert.Equal(1, model.Number);

        field.ErrorText = "Pick a number";
        Assert.Equal("Pick a number", field.OnScreen);
    }

    [AvaloniaTheory]
    [InlineData(Checkbox)]
    [InlineData(Toggle)]
    public void W04_A_Null_Flag_Doesnt_Convert_Either_Unless_The_Binding_Says_What_It_Is(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(model, nameof(Model.Unanswered));
        using var scene = new Scene(field.Host);
        Assert.StartsWith("Could not convert '(null)'", field.OnScreen);
        field.AssertShows(false);

        field.Choose(true);
        field.AssertNoError();
        Assert.True(model.Unanswered);

        field.Host.Bind(field.ValueProperty, new Binding(nameof(Model.Unanswered)) { Source = field.Host.Tag = new Model(), TargetNullValue = false });
        field.AssertNoError();
        field.AssertShows(false);
    }

    // ── The app's own text and classes ───────────────────────────────────────────────────────

    /// <summary>Avalonia leaves a broken path out of the validation errors, so a view model that isn't there yet isn't one.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W04_A_Null_On_The_Way_To_The_Value_Is_No_Error(string tag)
    {
        var field = new Field(tag).Bind(new { Order = (Model?)null }, "Order.Flag", "Order.Choice");
        using var scene = new Scene(field.Host);
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [MemberData(nameof(TagsAndThemes))]
    public void W05_The_Apps_ErrorText_Beats_The_Errors_Own(string tag, bool themed) => InTheme(themed, () =>
    {
        var model = new Model();
        model.SetErrors("From the model");
        var field = new Field(tag) { ErrorText = "From the app" }.Bind(model);
        using var scene = new Scene(Page(field.Host));
        Assert.Equal("From the app", field.OnScreen);
        Assert.Equal("From the app", field.HelpText);

        foreach (var none in new[] { null, "" })
        {
            field.ErrorText = none;
            Assert.Equal("From the model", field.OnScreen);
            Assert.Equal("From the model", field.HelpText);
            field.ErrorText = "From the app";
            Assert.Equal("From the app", field.OnScreen);
        }
    });

    [AvaloniaTheory]
    [MemberData(nameof(TagsAndThemes))]
    public void W06_The_Apps_Classes_Work_As_They_Did_And_Errors_Dont_Touch_Them(string tag, bool themed) => InTheme(themed, () =>
    {
        var model = new Model();
        var field = new Field(tag) { ErrorText = "Error" }.Bind(model);
        using var scene = new Scene(Page(field.Host));

        // One class isn't enough, with no error.
        field.Host.Classes.Add("ion-invalid");
        Assert.Null(field.OnScreen);

        model.SetErrors("From the model");
        Assert.Equal("Error", field.OnScreen);
        Assert.DoesNotContain("ion-touched", field.Host.Classes);

        // Both, and the error gone: the app still says it's invalid.
        field.Host.Classes.Add("ion-touched");
        model.SetErrors();
        Assert.False(DataValidationErrors.GetHasErrors(field.Host));
        Assert.Equal("Error", field.OnScreen);
        Assert.Equal("Error", field.HelpText);

        field.Host.Classes.Remove("ion-touched");
        Assert.Contains("ion-invalid", field.Host.Classes);
        field.AssertNoError();
    });

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W07_Errors_With_No_Binding_The_First_With_A_Text_And_An_ErrorConverter(string tag)
    {
        var field = new Field(tag);
        using var scene = new Scene(field.Host);
        DataValidationErrors.SetErrors(field.Host, ["", new InvalidOperationException("From the server"), "Second"]);
        Assert.Equal("From the server", field.OnScreen);
        Assert.Equal("From the server", field.HelpText);

        // An error with nothing to say is still an error.
        DataValidationErrors.SetErrors(field.Host, [""]);
        Assert.Contains(":error", field.Host.Classes);
        Assert.True(string.IsNullOrEmpty(field.OnScreen));

        DataValidationErrors.SetErrorConverter(field.Host, _ => "Reworded");
        Assert.Equal("Reworded", field.OnScreen);
        DataValidationErrors.SetErrorConverter(field.Host, _ => null!);
        field.AssertNoError();

        DataValidationErrors.SetErrorConverter(field.Host, null);
        DataValidationErrors.ClearErrors(field.Host);
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W08_Out_Of_The_Page_And_Back_It_Shows_The_Error_It_Has_Then(string tag)
    {
        var model = new Model();
        model.SetErrors("Before");
        var field = new Field(tag);
        field.Host.Bind(field.ValueProperty, new Binding(field.IsFlag ? nameof(Model.Flag) : nameof(Model.Choice)));
        var page = new StackPanel { DataContext = model, Children = { field.Host } };
        using var scene = new Scene(page);
        Assert.Equal("Before", field.OnScreen);

        page.Children.Clear();
        Settle();
        Assert.False(DataValidationErrors.GetHasErrors(field.Host));
        page.Children.Add(field.Host);
        Settle();
        Assert.Equal("Before", field.OnScreen);

        page.Children.Clear();
        Settle();
        model.SetErrors();
        page.Children.Add(field.Host);
        Settle();
        field.AssertNoError();
    }

    /// <summary>
    /// Avalonia 12.1.4's, as <see cref="TextFieldValidationTests"/>' V17 has it on a <see cref="TextBox"/>: when that one fails, it's
    /// fixed, and the known gap in the controls' READMEs can go.
    /// </summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W16_An_Error_The_Model_Cleared_By_Itself_Stays_Until_The_User_Or_The_App_Clears_It(string tag)
    {
        var field = new Field(tag);
        var model = new Model { Validate = value => Equals(value, field.Bad) ? ["Not that"] : [] };
        field.Bind(model);
        using var scene = new Scene(field.Host);
        (model.Flag, model.Choice) = (false, "b");
        (model.Flag, model.Choice) = (true, "a");
        Assert.False(model.HasErrors);
        field.AssertShows(field.Good);
        Assert.Equal("Not that", field.OnScreen);

        DataValidationErrors.ClearErrors(field.Host);
        field.AssertNoError();
    }

    // ── Where, and what a screen reader hears ────────────────────────────────────────────────

    [AvaloniaTheory]
    [MemberData(nameof(TagsAndThemes))]
    public void W09_Only_The_Control_Has_The_Error_Not_Its_Children_Nor_The_Item_Around_It(string tag, bool themed) => InTheme(themed, () =>
    {
        var model = new Model();
        model.SetErrors("Not that");
        var field = new Field(tag).Bind(model);
        AvonicItem item;
        if (field.Host is AvonicRadioGroup group)
        {
            // A radio in an item, as an app has them.
            var radio = (AvonicRadio)group.Items[1]!;
            group.Items.Remove(radio);
            group.Items.Add(item = new AvonicItem { Content = radio });
        }
        else
        {
            item = new AvonicItem { Content = field.Host };
        }

        using var scene = new Scene(new AvonicList { Items = { field.Host is AvonicRadioGroup ? field.Host : item } });
        Assert.Equal("Not that", field.OnScreen);
        var others = scene.Window.GetVisualDescendants().OfType<Control>().Where(control => control != field.Host).ToList();
        Assert.Contains(item, others);
        Assert.All(others, control =>
        {
            Assert.False(DataValidationErrors.GetHasErrors(control));
            Assert.DoesNotContain(":error", control.Classes);
            Assert.DoesNotContain("Not that", ControlAutomationPeer.CreatePeerForElement(control).GetHelpText() ?? "");
        });

        // A choice made in one of them, with the error there.
        field.Choose(field.Bad);
        Assert.Equal(field.Bad, field.Host.GetValue(field.ValueProperty));
        Assert.All(others, control => Assert.False(DataValidationErrors.GetHasErrors(control)));
    });

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W10_A_Screen_Reader_Is_Told_Of_Each_New_Text_Once(string tag)
    {
        var model = new Model();
        var field = new Field(tag) { HelperText = "Helper" }.Bind(model);
        using var scene = new Scene(field.Host);
        var raised = HelpTexts(field.Peer);

        model.SetErrors("First");
        model.SetErrors("Second");
        model.SetErrors();
        Assert.Equal(["First", "Second", "Helper"], raised);
    }

    /// <summary>An empty list goes by way of a moment with no error left but <c>HasErrors</c> still true, which isn't told.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W10_The_Moment_Before_The_Last_Error_Goes_Isnt_Told(string tag)
    {
        var field = new Field(tag) { HelperText = "Helper" };
        using var scene = new Scene(field.Host);
        var raised = HelpTexts(field.Peer);
        DataValidationErrors.SetErrors(field.Host, ["First"]);
        DataValidationErrors.SetErrors(field.Host, new List<object>());
        Assert.Equal(["First", "Helper"], raised);
    }

    /// <summary>The control's text is the same all along, so only the errors coming and going say that it shows.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W10_A_Screen_Reader_Is_Told_Of_The_Apps_Own_Error_Text_Too(string tag)
    {
        var model = new Model();
        var field = new Field(tag) { HelperText = "Helper", ErrorText = "Mine" }.Bind(model);
        using var scene = new Scene(field.Host);
        var raised = HelpTexts(field.Peer);
        model.SetErrors("First");
        model.SetErrors();
        Assert.Equal(["Mine", "Helper"], raised);
    }

    /// <summary>
    /// Avalonia sets the raw errors, and then the converted ones: what the app rewords or drops isn't said, nor shown, in between.
    /// </summary>
    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    [InlineData(OneTimeCode)]
    public void W10_What_An_Error_Converter_Rewords_Or_Drops_Is_Never_Said(string tag)
    {
        var host = tag == OneTimeCode ? new AvonicInputOtp() : new Field(tag).Host;
        DataValidationErrors.SetErrorConverter(host, error => error is TimeoutException ? null! : $"Reworded {error}");
        using var scene = new Scene(host);
        var raised = HelpTexts(ControlAutomationPeer.CreatePeerForElement(host));
        var shown = new List<object?>();
        host.PropertyChanged += (_, e) =>
        {
            if (e.Property.Name == "ShownErrorText")
            {
                shown.Add(e.NewValue);
            }
        };

        DataValidationErrors.SetErrors(host, ["one"]);
        DataValidationErrors.SetErrors(host, ["two"]);
        DataValidationErrors.SetErrors(host, [new TimeoutException("The server's address")]);
        Assert.Equal(["Reworded one", "Reworded two", ""], raised.Select(text => text ?? ""));
        Assert.Equal(tag is OneTimeCode or Checkbox ? [] : ["Reworded one", "Reworded two", null], shown);
    }

    /// <summary>What's told is what the peer then says, so nothing while the app's own help text comes first, and the tip once that does.</summary>
    [AvaloniaTheory]
    [InlineData(Checkbox)]
    [InlineData(RadioGroup)]
    [InlineData(OneTimeCode)]
    public void W10_What_Is_Told_Is_What_The_Peer_Says(string tag)
    {
        var host = tag == OneTimeCode ? new AvonicInputOtp() : new Field(tag).Host;
        ToolTip.SetTip(host, "Tip");
        using var scene = new Scene(host);
        var peer = ControlAutomationPeer.CreatePeerForElement(host);
        var raised = HelpTexts(peer);
        DataValidationErrors.SetErrors(host, ["Not that"]);
        DataValidationErrors.ClearErrors(host);
        Assert.Equal(["Not that", "Tip"], raised);
        Assert.Equal("Tip", peer.GetHelpText());

        AutomationProperties.SetHelpText(host, "Mine");
        raised.Clear();
        DataValidationErrors.SetErrors(host, ["Not that"]);
        DataValidationErrors.ClearErrors(host);
        Assert.Empty(raised);
        Assert.Equal("Mine", peer.GetHelpText());
    }

    /// <summary>The hint comes before a tip with the app's classes too, as a browser takes aria-describedby before title.</summary>
    [AvaloniaTheory]
    [InlineData(Checkbox)]
    [InlineData(Toggle)]
    [InlineData(RadioGroup)]
    public void W10_The_Hint_Comes_Before_A_Tip(string tag)
    {
        var field = new Field(tag) { HelperText = "Helper", ErrorText = "Required" };
        ToolTip.SetTip(field.Host, "Tip");
        using var scene = new Scene(field.Host);
        var raised = HelpTexts(field.Peer);
        Assert.Equal("Helper", field.HelpText);
        field.Host.Classes.AddRange(["ion-touched", "ion-invalid"]);
        Assert.Equal("Required", field.HelpText);
        Assert.Equal(["Required"], raised);

        field.Host.Classes.RemoveAll(["ion-touched", "ion-invalid"]);
        (field.HelperText, field.ErrorText) = (null, null);
        Assert.Equal("Tip", field.HelpText);
    }

    [AvaloniaTheory]
    [InlineData(Checkbox)]
    [InlineData(Toggle)]
    public void W10_The_Helper_Text_Leaves_The_Name_While_Theres_An_Error(string tag)
    {
        var model = new Model();
        var field = new Field(tag) { HelperText = "Helper" }.Bind(model);
        using var scene = new Scene(field.Host);
        Assert.Equal("Label Helper", field.Peer.GetName());
        model.SetErrors("Not that");
        Assert.Equal("Label", field.Peer.GetName());
        model.SetErrors();
        Assert.Equal("Label Helper", field.Peer.GetName());
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W11_The_Peer_Never_Gives_The_Raw_Errors(string tag)
    {
        var field = new Field(tag).Bind(new Model(), nameof(Model.PickyFlag), nameof(Model.PickyChoice));
        using var scene = new Scene(field.Host);
        field.Choose(field.Bad);

        // Avalonia's own peer gives each error's ToString(), a setter's exception with its stack.
        var error = Assert.Single(DataValidationErrors.GetErrors(field.Host)!);
        Assert.Contains("   at ", error.ToString());
        Assert.DoesNotContain("   at ", field.HelpText);

        // Nor when the error has nothing to say.
        DataValidationErrors.SetErrors(field.Host, [new InvalidOperationException("")]);
        Assert.True(string.IsNullOrEmpty(field.HelpText), field.HelpText);

        if (field.Host is not AvonicSelect)
        {
            // A tip then, as Avalonia's; and the app's own help text wins, as it did. A select gives neither.
            ToolTip.SetTip(field.Host, "Tip");
            Assert.Equal("Tip", field.HelpText);
            field.ErrorText = "Error";
            Assert.Equal("Error", field.HelpText);
            AutomationProperties.SetHelpText(field.Host, "From the app");
            Assert.Equal("From the app", field.HelpText);
        }
    }

    [AvaloniaTheory]
    [MemberData(nameof(Tags))]
    public void W12_The_Error_Has_Its_Room_Only_While_Its_There(string tag) => InstalledTheme.Run(_ =>
    {
        var model = new Model();
        var field = new Field(tag).Bind(model);
        using var scene = new Scene(Page(field.Host));
        var height = field.Host.Bounds.Height;

        model.SetErrors("Not that");
        Settle();
        Assert.True(field.Host.Bounds.Height > height, $"{field.Host.Bounds.Height} is no more than {height}");
        model.SetErrors();
        Settle();
        Assert.Equal(height, field.Host.Bounds.Height);
    });

    [AvaloniaTheory]
    [InlineData(Checkbox)]
    [InlineData(Toggle)]
    public void W12_With_No_Label_Only_A_Screen_Reader_Has_The_Text_As_Ionics_Is_In_The_Label(string tag) => InstalledTheme.Run(_ =>
    {
        var field = new Field(tag);
        ((ContentControl)field.Host).Content = null;
        using var scene = new Scene(Page(field.Host));
        DataValidationErrors.SetErrors(field.Host, ["Not that"]);
        Settle();
        Assert.Contains(":error", field.Host.Classes);
        Assert.Null(field.OnScreen);
        Assert.Equal("Not that", field.HelpText);
    });

    /// <summary>Avalonia's text for a failed conversion is long, and an app writes its own model's: a line of text wraps, as Ionic's.</summary>
    [AvaloniaTheory]
    [MemberData(nameof(TagsAndThemes))]
    public void W18_A_Long_Error_Wraps(string tag, bool themed) => InTheme(themed, () =>
    {
        var field = new Field(tag);
        using var scene = new Scene(Page(field.Host), 200, 400);
        DataValidationErrors.SetErrors(field.Host, ["Could not convert 'x' (System.String) to System.Int32."]);
        Settle();
        var text = field.Host.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_ErrorText");
        Assert.True(text.TextLayout.TextLines.Count > 1, $"{text.TextLayout.TextLines.Count} line");
        Assert.InRange(text.TextLayout.Width, 1, 200);
    });

    // ── The select's interface ───────────────────────────────────────────────────────────────

    [AvaloniaFact]
    public void W13_An_Error_While_The_Selects_Popover_Is_Open_Shows_On_The_Select_And_Leaves_The_Popover_Alone()
    {
        using var stage = new Stage();
        var model = new Model { Validate = value => ((IList)value!).Contains("b") ? ["Not that"] : [], Choices = new List<string> { "a" } };
        var field = new Field(Select);
        var select = (AvonicSelect)field.Host;
        select.Interface = SelectInterface.Popover;
        select.Multiple = true;
        field.Bind(model, choice: nameof(Model.Choices));
        stage.Page.Children.Add(new StackPanel { Width = 390, Children = { new AvonicItem { Content = select } } });
        Stage.Settle();
        stage.Render();

        void Tap(Visual visual)
        {
            stage.Render();
            stage.Click(visual.TranslatePoint(new Point(visual.Bounds.Width / 2, visual.Bounds.Height / 2), stage.Window)!.Value);
        }

        Tap(select);
        stage.After(600);
        var popover = Assert.IsType<AvonicPopover>(select.Overlay);
        var rows = popover.GetVisualDescendants().OfType<AvonicItem>().ToList();
        Tap(rows[1]);
        stage.After(600);

        // The choice stands in the popover, which stays open, and nothing in it is in error.
        Assert.Equal(["a", "b"], model.Choices);
        Assert.Equal("Not that", field.OnScreen);
        Assert.Same(popover, select.Overlay);
        Assert.Contains(SelectOptionList.CheckboxCheckedClass, rows[1].Classes);
        Assert.All(popover.GetVisualDescendants().OfType<Control>(), control => Assert.False(DataValidationErrors.GetHasErrors(control)));

        Tap(rows[1]);
        stage.After(600);
        Assert.Equal(["a"], model.Choices);
        field.AssertNoError();
        Assert.Same(popover, select.Overlay);
    }

    // ── The one-time password ────────────────────────────────────────────────────────────────

    /// <summary>A model with a code, as text or as a number.</summary>
    private sealed class Login
    {
        public int Number { get; set; }

        public string Code
        {
            get;
            set => field = value.Contains('9') ? throw new ArgumentException("That code has expired") : value;
        } = "";
    }

    private static (AvonicInputOtp Otp, AutomationPeer Peer) Otp(string path, InputOtpType type = InputOtpType.Number)
    {
        var otp = new AvonicInputOtp { Type = type, Content = "Description" };
        // A binding holds its source weakly, so the control holds it.
        otp.Tag = new Login();
        otp.Bind(AvonicInputOtp.ValueProperty, new Binding(path) { Source = otp.Tag });
        return (otp, ControlAutomationPeer.CreatePeerForElement(otp));
    }

    [AvaloniaFact]
    public void W14_The_OTPs_Error_Is_Its_Groups_Hint_And_It_Shows_No_Text()
    {
        var (otp, peer) = Otp(nameof(Login.Code));
        using var scene = new Scene(otp);
        var raised = HelpTexts(peer);
        var boxes = otp.GetVisualDescendants().OfType<InputOtpBox>().ToList();
        boxes[0].Focus();
        scene.Window.KeyTextInput("9");
        Settle();

        Assert.Contains(":error", otp.Classes);
        Assert.Equal("That code has expired", peer.GetHelpText());
        Assert.Equal("9", otp.Value);
        Assert.Equal("9", boxes[0].Text);
        Assert.DoesNotContain(otp.GetVisualDescendants().OfType<TextBlock>(), text => text.Text?.Contains("expired") == true);

        // The boxes have the look, and no error of their own.
        Assert.All(boxes, box =>
        {
            Assert.Contains(":ion-invalid", box.Classes);
            Assert.Contains(":ion-touched", box.Classes);
            Assert.False(DataValidationErrors.GetHasErrors(box));
            Assert.True(string.IsNullOrEmpty(ControlAutomationPeer.CreatePeerForElement(box).GetHelpText()));
        });

        otp.Value = "1";
        Assert.DoesNotContain(":error", otp.Classes);
        Assert.All(boxes, box =>
        {
            Assert.DoesNotContain(":ion-invalid", box.Classes);
            Assert.DoesNotContain(":ion-touched", box.Classes);
        });
        Assert.True(string.IsNullOrEmpty(peer.GetHelpText()));
        Assert.Equal(["That code has expired", ""], raised.Select(text => text ?? ""));
    }

    [AvaloniaFact]
    public void W14_A_Code_That_Doesnt_Convert_Isnt_Quoted()
    {
        var (otp, peer) = Otp(nameof(Login.Number), InputOtpType.Text);
        using var scene = new Scene(otp);
        var raised = HelpTexts(peer);
        otp.Value = "x7";
        Assert.Contains(":error", otp.Classes);
        Assert.Contains("'x7'", DataValidationErrors.GetErrors(otp)!.Single().ToString());
        Assert.True(string.IsNullOrEmpty(peer.GetHelpText()), peer.GetHelpText());
        Assert.Empty(raised);

        AutomationProperties.SetHelpText(otp, "Digits only");
        Assert.Equal("Digits only", peer.GetHelpText());
    }

    [AvaloniaFact]
    public void W14_The_Apps_Classes_On_An_OTP_Stay_When_The_Error_Goes()
    {
        var (otp, _) = Otp(nameof(Login.Code));
        using var scene = new Scene(otp);
        var box = otp.GetVisualDescendants().OfType<InputOtpBox>().First();
        otp.Classes.Add(AvonicInputOtp.InvalidClass);
        otp.Value = "9";
        Assert.Contains(":ion-touched", box.Classes);
        Assert.DoesNotContain(AvonicInputOtp.TouchedClass, otp.Classes);

        otp.Value = "1";
        Assert.Contains(AvonicInputOtp.InvalidClass, otp.Classes);
        Assert.Contains(":ion-invalid", box.Classes);
        Assert.DoesNotContain(":ion-touched", box.Classes);
    }

    [AvaloniaFact]
    public void W16_An_OTPs_Error_The_Model_Cleared_By_Itself_Stays_Too()
    {
        var model = new Model { Validate = value => Equals(value, "b") ? ["Not that"] : [] };
        var otp = new AvonicInputOtp { Type = InputOtpType.Text };
        otp.Bind(AvonicInputOtp.ValueProperty, new Binding(nameof(Model.Choice)) { Source = model });
        using var scene = new Scene(otp);
        model.Choice = "b";
        model.Choice = "a";
        Assert.False(model.HasErrors);
        Assert.Equal("a", otp.Value);
        Assert.True(DataValidationErrors.GetHasErrors(otp));

        DataValidationErrors.ClearErrors(otp);
        Assert.DoesNotContain(":error", otp.Classes);
    }

    // ── The look ─────────────────────────────────────────────────────────────────────────────

    /// <summary>What an error looks like, against the two classes: each control in each arrangement the theme's rules tell apart.</summary>
    public static TheoryData<string, string, bool> Looks()
    {
        var looks = new TheoryData<string, string, bool>();
        foreach (var inItem in new[] { false, true })
        {
            foreach (var placement in new[] { "Start", "Stacked" })
            {
                looks.Add(Checkbox, placement, inItem);
                looks.Add(Toggle, placement, inItem);
            }

            looks.Add(RadioGroup, "", inItem);
            foreach (var fill in new[] { "", "Solid", "Outline" })
            {
                foreach (var placement in new[] { "Start", "Floating", "Stacked" })
                {
                    looks.Add(Select, $"{fill} {placement}", inItem);
                }
            }
        }

        return looks;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void W15_An_Error_Looks_As_The_Two_Classes_Do(string tag, string look, bool inItem) => InstalledTheme.Run(_ => AssertSameLook(
        () =>
        {
            var field = new Field(tag) { ErrorText = "Error text", HelperText = "Helper" };
            switch (field.Host)
            {
                case AvonicCheckbox checkbox:
                    checkbox.LabelPlacement = Enum.Parse<CheckboxLabelPlacement>(look);
                    break;
                case AvonicToggle toggle:
                    toggle.LabelPlacement = Enum.Parse<ToggleLabelPlacement>(look);
                    break;
                case AvonicSelect select:
                    var (fill, placement) = (look.Split(' ')[0], look.Split(' ')[1]);
                    select.Fill = fill == "" ? null : Enum.Parse<SelectFill>(fill);
                    select.LabelPlacement = Enum.Parse<SelectLabelPlacement>(placement);
                    select.Value = "a";
                    break;
            }

            // The group is around the items, in a list; the others are in one.
            Control page = !inItem ? field.Host
                : new AvonicList { Items = { tag == RadioGroup ? field.Host : new AvonicItem { Content = field.Host } } };
            return (field.Host, page);
        },
        host =>
        {
            // The error's own text, where the classes' control has the app's.
            host.SetValue(AvaloniaPropertyRegistry.Instance.GetRegistered(host).First(property => property.Name == "ErrorText"), null);
            DataValidationErrors.SetErrors(host, ["Error text"]);
        }));

    /// <summary>The OTP's fill, with and without a colour, focus and the app's valid class.</summary>
    public static TheoryData<string, string?, bool, bool> OtpLooks()
    {
        var looks = new TheoryData<string, string?, bool, bool>();
        foreach (var fill in new[] { "Outline", "Solid" })
        {
            foreach (var color in new[] { null, "tertiary" })
            {
                looks.Add(fill, color, false, false);
                looks.Add(fill, color, false, true);

                // With a colour the app's ion-valid beats ion-invalid, in Ionic's order too, so there's no invalid look to give.
                if (color is null)
                {
                    looks.Add(fill, color, true, false);
                    looks.Add(fill, color, true, true);
                }
            }
        }

        return looks;
    }

    [AvaloniaTheory]
    [MemberData(nameof(OtpLooks))]
    public void W15_An_OTPs_Error_Looks_As_The_Two_Classes_Do(string fill, string? color, bool valid, bool focused) => InstalledTheme.Run(_ => AssertSameLook(
        () =>
        {
            var otp = new AvonicInputOtp { Fill = Enum.Parse<InputOtpFill>(fill), Color = color, Value = "12" };
            if (valid)
            {
                otp.Classes.Add(AvonicInputOtp.ValidClass);
            }

            return (otp, otp);
        },
        host => DataValidationErrors.SetErrors(host, ["Error text"]),
        host =>
        {
            if (focused)
            {
                host.GetVisualDescendants().OfType<InputOtpBox>().First().Focus();
            }
        }));

    /// <summary>The five with an error, for the docs' picture, light and dark: <c>AVONIC_CAPTURE_DIR</c> says where.</summary>
    [AvaloniaTheory]
    [InlineData("light")]
    [InlineData("dark")]
    public void W17_The_Five_On_A_Page(string palette) => InstalledTheme.Run(theme =>
    {
        if (palette == "dark")
        {
            theme.Resources.MergedDictionaries.Add(new ResourceInclude(new Uri("avares://Avonic.Themes/"))
            {
                Source = new Uri("avares://Avonic.Themes/Tokens/Palettes/Dark.axaml"),
            });
        }

        // With no ErrorText and no classes: the texts are the errors' own.
        var terms = new AvonicCheckbox { Content = "I accept the terms", HelperText = "Read them first" };
        var alerts = new AvonicToggle { Content = "Two-step sign-in", HelperText = "A code each time" };
        var size = new AvonicRadioGroup
        {
            Items =
            {
                new AvonicItem { Content = new AvonicRadio { Value = "s", Content = "Small" } },
                new AvonicItem { Content = new AvonicRadio { Value = "l", Content = "Large" } },
            },
        };
        var fruit = new AvonicSelect { Label = "Fruit", Placeholder = "Pick one", Fill = SelectFill.Outline, LabelPlacement = SelectLabelPlacement.Stacked };
        var code = new AvonicInputOtp { Value = "12" };
        DataValidationErrors.SetErrors(terms, ["You have to accept them"]);
        DataValidationErrors.SetErrors(alerts, ["Your team needs this on"]);
        DataValidationErrors.SetErrors(size, ["Pick a size"]);
        DataValidationErrors.SetErrors(fruit, [new ArgumentException("Pick a fruit")]);
        DataValidationErrors.SetErrors(code, ["That code has expired"]);

        var page = Page(
            new AvonicList { Items = { new AvonicItem { Content = terms }, new AvonicItem { Content = alerts }, size } },
            new Border { Padding = new Thickness(16), Child = fruit },
            code);
        using var scene = new Scene(page, 390, 480);
        scene.Window.Bind(TemplatedControl.BackgroundProperty, scene.Window.GetResourceObservable("Avonic.BackgroundColorBrush"));
        page.Bind(TextElement.ForegroundProperty, page.GetResourceObservable("Avonic.TextColorBrush"));
        scene.Window.SetRenderScaling(2);
        Settle();
        using var frame = scene.Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("no frame");
        Frames.Save(frame, $"avonic-validation-{palette}.png");

        var texts = scene.Window.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible).Select(text => text.Text).ToList();
        Assert.All(new[] { "You have to accept them", "Your team needs this on", "Pick a size", "Pick a fruit" }, text => Assert.Contains(text, texts));
        Assert.DoesNotContain("That code has expired", texts);
    });

    private static void AssertSameLook(Func<(TemplatedControl Host, Control Page)> make, Action<TemplatedControl> error, Action<TemplatedControl>? shown = null)
    {
        WriteableBitmap Frame(Action<TemplatedControl> mark)
        {
            var (host, page) = make();
            mark(host);
            using var scene = new Scene(Page(page), 390, 260);
            scene.Window.Background = Brushes.White;
            shown?.Invoke(host);
            Settle();
            return scene.Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("no frame");
        }

        using var valid = Frame(_ => { });
        using var classes = Frame(host => host.Classes.AddRange(["ion-touched", "ion-invalid"]));
        using var errors = Frame(error);
        Assert.True(Frames.DifferingRows(valid, classes) > 0);
        Frames.AssertSameFrame(classes, errors);
    }
}
