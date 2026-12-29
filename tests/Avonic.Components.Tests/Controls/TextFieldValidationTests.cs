using System.Collections;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A binding's validation errors on <see cref="AvonicInput"/> and <see cref="AvonicTextarea"/> (#379), named after "Validation
/// errors" in docs/components/ion-input/PLAN.md. An extension: Ionic has only the app's <c>ion-touched</c> and <c>ion-invalid</c>,
/// whose look the errors give. What Avalonia's own <see cref="TextBox"/> does with the same binding is the reference for when.
/// </summary>
public class TextFieldValidationTests
{
    // ── Fixtures ─────────────────────────────────────────────────────────────────────────────

    private const string Input = "ion-input";
    private const string Textarea = "ion-textarea";

    private sealed class Model : INotifyDataErrorInfo, INotifyPropertyChanged
    {
        private readonly Dictionary<string, object?[]> _errors = [];
        private string _name = "";
        private int _age;

        /// <summary>The errors <see cref="Name"/>'s setter gives itself, if any, from the value.</summary>
        public Func<string, object?[]>? Validate { get; init; }

        public string Name
        {
            get => _name;
            set
            {
                _name = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
                if (Validate is not null)
                {
                    SetErrors(nameof(Name), Validate(value));
                }
            }
        }

        public int Age
        {
            get => _age;
            set
            {
                _age = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Age)));
            }
        }

        public string Picky
        {
            get => _name;
            set => _name = value.Length < 3 ? throw new ArgumentException("At least 3 characters") : value;
        }

        public bool HasErrors => _errors.Values.Any(errors => errors.Length > 0);

        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

        public event PropertyChangedEventHandler? PropertyChanged;

        public Model SetErrors(string property, params object?[] errors)
        {
            _errors[property] = errors;
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(property));
            return this;
        }

        public IEnumerable GetErrors(string? propertyName) => _errors.GetValueOrDefault(propertyName ?? "", []);
    }

    /// <summary>The input or the textarea, by what they share.</summary>
    private sealed class Field
    {
        public Field(string tag)
        {
            Host = tag == Input ? new AvonicInput { Label = "Label" } : new AvonicTextarea { Label = "Label" };
        }

        public TemplatedControl Host { get; }

        public AvaloniaProperty<string?> ValueProperty => Host is AvonicInput ? AvonicInput.ValueProperty : AvonicTextarea.ValueProperty;

        public string? Value
        {
            get => Host.GetValue((StyledProperty<string?>)ValueProperty);
            set => Host.SetValue((StyledProperty<string?>)ValueProperty, value);
        }

        public string? ErrorText
        {
            set => Host.SetValue(Host is AvonicInput ? AvonicInput.ErrorTextProperty : AvonicTextarea.ErrorTextProperty, value);
        }

        public string? HelperText
        {
            set => Host.SetValue(Host is AvonicInput ? AvonicInput.HelperTextProperty : AvonicTextarea.HelperTextProperty, value);
        }

        public string? ShownErrorText => (Host as AvonicInput)?.ShownErrorText ?? (Host as AvonicTextarea)?.ShownErrorText;

        public TextBox Native => (Host as AvonicInput)?.GetInputElement() ?? ((AvonicTextarea)Host).GetInputElement()!;

        public T Part<T>(string name) where T : Control =>
            Host.GetVisualDescendants().OfType<T>().First(control => control.Name == name);

        /// <summary>The error text on the screen, or null when none is.</summary>
        public string? OnScreen
        {
            get
            {
                var error = Part<TextBlock>("PART_ErrorText");
                return error.IsEffectivelyVisible ? error.Text ?? "" : null;
            }
        }

        public string? HelpText => ControlAutomationPeer.CreatePeerForElement(Native).GetHelpText();

        /// <summary>What the control around the native field says, which some platforms hand on too.</summary>
        public string? HostHelpText => ControlAutomationPeer.CreatePeerForElement(Host).GetHelpText();

        /// <summary>Held here, as a binding holds its source weakly: a collection would otherwise take a model nothing else has.</summary>
        private object? _source;

        public Field Bind(string path, object? source = null)
        {
            _source = source;
            Host.Bind(ValueProperty, source is null ? new Binding(path) : new Binding(path) { Source = source });
            return this;
        }

        /// <summary>The user replaces the text.</summary>
        public void Edit(string text)
        {
            Native.Text = text;
            Settle();
        }

        public void AssertNoError()
        {
            Assert.False(DataValidationErrors.GetHasErrors(Host));
            Assert.DoesNotContain(":error", Host.Classes);
            Assert.Null(OnScreen);
        }
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();

    private static StackPanel Page(params Control[] children)
    {
        var page = new StackPanel { [TextElement.FontSizeProperty] = 16.0 };
        page.Bind(TextElement.FontFamilyProperty, page.GetResourceObservable("Avonic.FontFamily"));
        page.Children.AddRange(children);
        return page;
    }

    // ── The errors a binding gives ───────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V01_A_Models_Error_Shows_At_Once_As_On_A_TextBox_And_Is_The_Native_Fields_Hint(string tag)
    {
        var model = new Model().SetErrors(nameof(Model.Name), "Name is required");
        var field = new Field(tag) { HelperText = "As on your card" }.Bind(nameof(Model.Name), model);
        var box = new TextBox();
        box.Bind(TextBox.TextProperty, new Binding(nameof(Model.Name)) { Source = model });
        using var scene = new Scene(new StackPanel { Children = { field.Host, box } });

        // Nobody has been in the field. Avalonia's own text box is in error already, and so is this.
        Assert.True(DataValidationErrors.GetHasErrors(box));
        Assert.Contains(":error", box.Classes);
        Assert.True(DataValidationErrors.GetHasErrors(field.Host));
        Assert.Contains(":error", field.Host.Classes);

        Assert.Equal("Name is required", field.OnScreen);
        Assert.False(field.Part<TextBlock>("PART_HelperText").IsVisible);
        Assert.Equal("Name is required", field.HelpText);

        // Once, and not again from a DataValidationErrors in the template.
        Assert.Single(field.Host.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Name is required");
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V02_An_Edit_The_Model_Rejects_Shows_Its_Error_And_One_It_Takes_Clears_It(string tag)
    {
        var model = new Model { Validate = name => name.Length < 3 ? [$"{name.Length} is too short"] : [] };
        var field = new Field(tag) { HelperText = "Helper" }.Bind(nameof(Model.Name), model);
        using var scene = new Scene(field.Host);
        field.AssertNoError();
        Assert.Equal("Helper", field.HelpText);

        field.Edit("a");
        Assert.Equal("a", model.Name);
        Assert.Equal("1 is too short", field.OnScreen);
        Assert.Equal("1 is too short", field.HelpText);

        // Another error in its place.
        field.Edit("ab");
        Assert.Equal("2 is too short", field.OnScreen);
        Assert.Equal("2 is too short", field.HelpText);

        field.Edit("abc");
        field.AssertNoError();
        Assert.True(field.Part<TextBlock>("PART_HelperText").IsEffectivelyVisible);
        Assert.Equal("Helper", field.HelpText);
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V03_A_Failed_Conversion_Shows_And_A_Good_Value_After_It_Clears_It(string tag)
    {
        var model = new Model { Age = 30 };
        var field = new Field(tag).Bind(nameof(Model.Age), model);
        using var scene = new Scene(field.Host);
        Assert.Equal("30", field.Native.Text);
        field.AssertNoError();

        field.Edit("abc");
        Assert.True(DataValidationErrors.GetHasErrors(field.Host));
        Assert.Contains("'abc'", field.OnScreen);
        Assert.Equal(field.OnScreen, field.HelpText);
        Assert.Equal("abc", field.Native.Text);
        Assert.Equal(30, model.Age);

        field.Edit("31");
        field.AssertNoError();
        Assert.Equal(31, model.Age);

        // Back to the value the model has kept, which changes nothing in it.
        field.Edit("abc");
        Assert.NotNull(field.OnScreen);
        field.Edit("31");
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V04_A_Setter_That_Throws_Shows_The_Exceptions_Message_Not_Its_Stack(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(nameof(Model.Picky), model);
        using var scene = new Scene(field.Host);

        field.Edit("ab");
        Assert.Equal("At least 3 characters", field.OnScreen);
        Assert.Equal("At least 3 characters", field.HelpText);
        Assert.Equal("ab", field.Native.Text);

        field.Edit("abc");
        field.AssertNoError();
        Assert.Equal("abc", model.Name);
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V05_The_First_Of_Several_Errors_With_A_Text_Shows(string tag)
    {
        // A ValidationResult is what CommunityToolkit's ObservableValidator gives, from data annotations.
        var model = new Model().SetErrors(nameof(Model.Name), new ValidationResult("First"), "Second");
        var field = new Field(tag).Bind(nameof(Model.Name), model);
        using var scene = new Scene(field.Host);
        Assert.Equal("First", field.OnScreen);

        model.SetErrors(nameof(Model.Name), "Second");
        Assert.Equal("Second", field.OnScreen);
        Assert.Equal("Second", field.HelpText);

        model.SetErrors(nameof(Model.Name), "", "Third");
        Assert.Equal("Third", field.OnScreen);

        // An error with nothing to say is still an error.
        model.SetErrors(nameof(Model.Name), "");
        Assert.Contains(":error", field.Host.Classes);
        Assert.Null(field.ShownErrorText);

        model.SetErrors(nameof(Model.Name));
        field.AssertNoError();
    }

    // ── The app's own text and classes ───────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V06_The_Apps_ErrorText_Beats_The_Errors_Own(string tag)
    {
        var model = new Model().SetErrors(nameof(Model.Name), "From the model");
        var field = new Field(tag) { ErrorText = "From the app" }.Bind(nameof(Model.Name), model);
        using var scene = new Scene(field.Host);
        Assert.Equal("From the app", field.OnScreen);
        Assert.Equal("From the app", field.HelpText);
        Assert.Equal("From the app", field.ShownErrorText);

        // None, null or empty: the error's.
        field.ErrorText = null;
        Assert.Equal("From the model", field.OnScreen);
        Assert.Equal("From the model", field.HelpText);
        field.ErrorText = "From the app";
        Assert.Equal("From the app", field.OnScreen);
        field.ErrorText = "";
        Assert.Equal("From the model", field.OnScreen);
        Assert.Equal("From the model", field.HelpText);
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V07_The_Apps_Classes_Work_As_They_Did_And_Errors_Dont_Touch_Them(string tag)
    {
        var model = new Model();
        var field = new Field(tag) { ErrorText = "Error" }.Bind(nameof(Model.Name), model);
        using var scene = new Scene(field.Host);

        // One class isn't enough, with no error.
        field.Host.Classes.Add(AvonicInput.InvalidClass);
        Assert.Null(field.OnScreen);

        model.SetErrors(nameof(Model.Name), "From the model");
        Assert.Equal("Error", field.OnScreen);
        Assert.DoesNotContain(AvonicInput.TouchedClass, field.Host.Classes);

        // Both, and the error gone: the app still says it's invalid.
        field.Host.Classes.Add(AvonicInput.TouchedClass);
        model.SetErrors(nameof(Model.Name));
        Assert.False(DataValidationErrors.GetHasErrors(field.Host));
        Assert.Equal("Error", field.OnScreen);
        Assert.Equal("Error", field.HelpText);

        field.Host.Classes.Remove(AvonicInput.TouchedClass);
        Assert.Contains(AvonicInput.InvalidClass, field.Host.Classes);
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V08_An_ErrorConverter_Rewords_An_Error_Or_Drops_It(string tag)
    {
        var field = new Field(tag).Bind(nameof(Model.Age), new Model());
        DataValidationErrors.SetErrorConverter(field.Host, error => error is InvalidCastException ? "Enter a number" : error);
        using var scene = new Scene(field.Host);
        field.Edit("abc");
        Assert.Equal("Enter a number", field.OnScreen);
        Assert.Equal("Enter a number", field.HelpText);

        DataValidationErrors.SetErrorConverter(field.Host, _ => null!);
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V09_Errors_The_App_Sets_Itself_Show_With_No_Binding(string tag)
    {
        var field = new Field(tag);
        using var scene = new Scene(field.Host);
        DataValidationErrors.SetErrors(field.Host, ["From the server"]);
        Assert.Equal("From the server", field.OnScreen);
        Assert.Equal("From the server", field.HelpText);

        DataValidationErrors.ClearErrors(field.Host);
        field.AssertNoError();
    }

    // ── When ─────────────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V10_A_Value_Set_In_Code_Is_Validated_From_Either_Side(string tag)
    {
        var model = new Model { Validate = name => name == "bad" ? ["Not that"] : [] };
        var field = new Field(tag).Bind(nameof(Model.Name), model);
        using var scene = new Scene(field.Host);

        field.Value = "bad";
        Assert.Equal("bad", model.Name);
        Assert.Equal("Not that", field.OnScreen);
        field.Value = "good";
        Assert.Equal("good", model.Name);
        field.AssertNoError();

        model.Name = "bad";
        Assert.Equal("bad", field.Native.Text);
        Assert.Equal("Not that", field.OnScreen);
        field.Edit("good");
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V11_Debounce_Delays_IonInput_Not_The_Error(string tag)
    {
        using var clock = new TestClock();
        var raised = 0;
        var field = new Field(tag).Bind(nameof(Model.Age), new Model());
        if (field.Host is AvonicInput input)
        {
            input.Debounce = 500;
            input.IonInput += (_, _) => raised++;
        }
        else if (field.Host is AvonicTextarea textarea)
        {
            textarea.Debounce = 500;
            textarea.IonInput += (_, _) => raised++;
        }

        using var scene = new Scene(field.Host);
        field.Edit("abc");
        Assert.Equal(0, raised);
        Assert.Contains("'abc'", field.OnScreen);

        clock.At(500);
        Assert.Equal(1, raised);
        Assert.Contains("'abc'", field.OnScreen);
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V12_Detached_And_Attached_Again_It_Shows_The_Error_It_Has_Then(string tag)
    {
        var model = new Model().SetErrors(nameof(Model.Name), "Before");
        var field = new Field(tag).Bind(nameof(Model.Name));
        var page = new StackPanel { DataContext = model, Children = { field.Host } };
        using var scene = new Scene(page);
        Assert.Equal("Before", field.OnScreen);

        // Out of the page it has no data context, so no error.
        page.Children.Clear();
        Settle();
        Assert.False(DataValidationErrors.GetHasErrors(field.Host));

        page.Children.Add(field.Host);
        Settle();
        Assert.Equal("Before", field.OnScreen);
        Assert.Equal("Before", field.HelpText);

        page.Children.Clear();
        Settle();
        model.SetErrors(nameof(Model.Name));
        page.Children.Add(field.Host);
        Settle();
        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V13_A_Binding_In_Its_Place_Brings_Its_Own_Errors(string tag)
    {
        var first = new Model().SetErrors(nameof(Model.Name), "First");
        var second = new Model().SetErrors(nameof(Model.Name), "Second");
        var field = new Field(tag).Bind(nameof(Model.Name), first);
        using var scene = new Scene(field.Host);
        Assert.Equal("First", field.OnScreen);

        field.Bind(nameof(Model.Name), second);
        Assert.Equal("Second", field.OnScreen);
        first.SetErrors(nameof(Model.Name), "Still first");
        Assert.Equal("Second", field.OnScreen);

        field.Bind(nameof(Model.Name), new Model());
        field.AssertNoError();

        // No binding: no errors.
        using (field.Host.Bind(field.ValueProperty, new Binding(nameof(Model.Name)) { Source = second }))
        {
            Assert.Equal("Second", field.OnScreen);
        }

        field.AssertNoError();
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V14_The_Bottom_Is_There_Only_While_There_Is_Something_In_It(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(nameof(Model.Name), model);
        using var scene = new Scene(new StackPanel { Children = { field.Host } });
        var bottom = field.Part<Border>("PART_Bottom");
        var height = field.Host.Bounds.Height;
        Assert.False(bottom.IsVisible);

        model.SetErrors(nameof(Model.Name), "Error");
        Settle();
        Assert.True(bottom.IsVisible);
        Assert.True(field.Host.Bounds.Height > height);

        model.SetErrors(nameof(Model.Name));
        Settle();
        Assert.False(bottom.IsVisible);
        Assert.Equal(height, field.Host.Bounds.Height);
    }

    [AvaloniaFact]
    public void V16_A_Failed_Conversion_Doesnt_Quote_A_Password()
    {
        var model = new Model();
        var field = new Field(Input).Bind(nameof(Model.Age), model);
        var input = (AvonicInput)field.Host;
        input.Type = InputType.Password;
        using var scene = new Scene(field.Host);
        field.Edit("12a");
        Assert.Contains(":error", input.Classes);
        Assert.Null(input.ShownErrorText);
        Assert.DoesNotContain("12a", field.HelpText ?? "");

        // An error in the model's own words shows.
        DataValidationErrors.SetErrors(input, [new InvalidCastException("'12a'"), "Digits only"]);
        Assert.Equal("Digits only", field.OnScreen);

        // The password toggle shows what was typed, and the error with it.
        field.Edit("12b");
        Assert.Null(input.ShownErrorText);
        input.Type = InputType.Text;
        Assert.Contains("'12b'", field.OnScreen);
        Assert.Contains("'12b'", field.HelpText);
        input.Type = InputType.Password;
        Assert.Null(input.ShownErrorText);
        Assert.DoesNotContain("12b", field.HelpText ?? "");

        input.ErrorText = "Digits only";
        Assert.Equal("Digits only", field.OnScreen);
    }

    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V18_The_Peer_Around_The_Native_Field_Doesnt_Give_The_Raw_Errors(string tag)
    {
        var model = new Model();
        var field = new Field(tag).Bind(nameof(Model.Age), model);
        ToolTip.SetTip(field.Host, "Tip");
        using var scene = new Scene(field.Host);
        Assert.Equal("Tip", field.HostHelpText);

        // Avalonia's own peer gives each error's ToString(): an exception's stack, and here what was typed, which can be a password.
        field.Edit("12a");
        Assert.True(DataValidationErrors.GetHasErrors(field.Host));
        Assert.Equal("Tip", field.HostHelpText);

        ToolTip.SetTip(field.Host, null);
        Assert.True(string.IsNullOrEmpty(field.HostHelpText), field.HostHelpText);

        AutomationProperties.SetHelpText(field.Host, "From the app");
        Assert.Equal("From the app", field.HostHelpText);
    }

    /// <summary>
    /// Avalonia 12.1.4's, which nothing here wants: when it fails for the <see cref="TextBox"/>, it's fixed, and the known gap in
    /// both READMEs and the entry in docs/infra/avalonia-issues.md can go.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(Input)]
    [InlineData(Textarea)]
    public void V17_An_Error_The_Model_Cleared_By_Itself_Stays_As_On_A_TextBox_Until_The_App_Clears_It(string tag)
    {
        var model = new Model { Validate = name => name == "bad" ? ["Not that"] : [] };
        var field = new Field(tag).Bind(nameof(Model.Name), model);
        var box = new TextBox();
        box.Bind(TextBox.TextProperty, new Binding(nameof(Model.Name)) { Source = model });
        using var scene = new Scene(new StackPanel { Children = { field.Host, box } });

        model.Name = "bad";
        model.Name = "good";
        Assert.False(model.HasErrors);
        Assert.True(DataValidationErrors.GetHasErrors(box));
        Assert.Equal("Not that", field.OnScreen);

        DataValidationErrors.ClearErrors(field.Host);
        field.AssertNoError();
    }

    // ── The look ─────────────────────────────────────────────────────────────────────────────

    public static TheoryData<string, string, string> Looks()
    {
        var looks = new TheoryData<string, string, string>();
        foreach (var tag in new[] { Input, Textarea })
        {
            foreach (var fill in new[] { "", "Solid", "Outline" })
            {
                foreach (var placement in new[] { "Start", "Floating", "Stacked" })
                {
                    looks.Add(tag, fill, placement);
                }
            }
        }

        return looks;
    }

    [AvaloniaTheory]
    [MemberData(nameof(Looks))]
    public void V15_An_Error_Looks_As_The_Two_Classes_Do(string tag, string fill, string placement) => InstalledTheme.Run(_ =>
    {
        Field Make()
        {
            var field = new Field(tag) { ErrorText = "Error text", HelperText = "Helper", Value = "x" };
            if (field.Host is AvonicInput input)
            {
                input.Fill = fill == "" ? null : Enum.Parse<InputFill>(fill);
                input.LabelPlacement = Enum.Parse<InputLabelPlacement>(placement);
            }
            else if (field.Host is AvonicTextarea textarea)
            {
                textarea.Fill = fill == "" ? null : Enum.Parse<TextareaFill>(fill);
                textarea.LabelPlacement = Enum.Parse<TextareaLabelPlacement>(placement);
            }

            return field;
        }

        WriteableBitmap Frame(Action<Field> mark)
        {
            var field = Make();
            mark(field);
            using var scene = new Scene(Page(field.Host), 390, 200);
            scene.Window.Background = Brushes.White;
            Settle();
            return scene.Window.CaptureRenderedFrame() ?? throw new InvalidOperationException("no frame");
        }

        using var valid = Frame(_ => { });
        using var classes = Frame(field => field.Host.Classes.AddRange([AvonicInput.TouchedClass, AvonicInput.InvalidClass]));

        // The error's own text, where the classes' field has the app's.
        using var errors = Frame(field =>
        {
            field.ErrorText = null;
            DataValidationErrors.SetErrors(field.Host, ["Error text"]);
        });
        Assert.True(Frames.DifferingRows(valid, classes) > 0);
        Frames.AssertSameFrame(classes, errors);
    });
}
