using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avonic.Components.Controls;

namespace MyApp.Tests;

public class TrapsTests
{
    [AvaloniaFact]
    public void A_handler_is_given_the_text()
    {
        string? text = null;
        var input = new AvonicInput { Label = "Name" };
        input.IonInput += (_, _) => text = input.Value; // keep it here, assert it below
        using var screen = new Screen(input);

        screen.Click(input);
        screen.Window.KeyTextInput("Ada");

        Assert.Equal("Ada", text);
    }
}
