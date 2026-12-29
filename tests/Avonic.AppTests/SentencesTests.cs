using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avonic.Components.Controls;

namespace MyApp.Tests;

/// <summary>What docs/testing-your-app.md says in a sentence, with no code of its own there.</summary>
public class SentencesTests
{
    [AvaloniaFact]
    public async Task A_toast_that_goes_by_itself_has_the_role_timeout()
    {
        using var screen = new Screen(new TasksPage());
        var toast = new AvonicToast { Message = "Saved", Duration = 50 };
        var gone = toast.OnDidDismiss();

        await toast.Present(screen.Window);

        Assert.Equal("timeout", (await gone).Role);
    }

    [AvaloniaFact]
    public async Task A_menus_open_and_close_are_awaited()
    {
        var menu = new AvonicMenu { ContentId = "main", Content = new TextBlock { Text = "In the menu" } };
        using var screen = new Screen(new Panel { Children = { menu, new Panel { Name = "main" } } });

        await menu.Open();
        Assert.True(screen.Shows("In the menu"));

        await menu.Close();
        Assert.False(screen.Shows("In the menu"));
    }

    [AvaloniaFact]
    public void An_assertion_in_a_handler_doesnt_fail_the_test()
    {
        var handled = 0;
        var input = new AvonicInput { Label = "Name" };
        input.IonInput += (_, _) =>
        {
            handled++;
            Assert.Fail("Avonic logs this and carries on.");
        };
        using var screen = new Screen(input);

        screen.Click(input);
        screen.Window.KeyTextInput("A");

        Assert.Equal(1, handled);
    }

    [AvaloniaFact]
    public void The_apps_start_up_code_stops_where_there_is_no_lifetime() => Assert.False(App.Started);

    [AvaloniaFact]
    public async Task An_alert_buttons_text_is_drawn_in_capitals()
    {
        using var screen = new Screen(new Panel());
        await new AvonicAlert { Buttons = [new AlertButton { Text = "Delete" }] }.Present(screen.Window);

        Assert.False(screen.Shows("Delete"));
        Assert.True(screen.Shows("DELETE"));
        Assert.Equal("Delete", screen.Find<AlertActionButton>().Text);
    }
}
