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
    public async Task An_overlay_made_in_code_has_to_be_given_its_window()
    {
        using var screen = new Screen(new TasksPage());

        await Assert.ThrowsAsync<InvalidOperationException>(() => new AvonicAlert { Header = "Sure?" }.Present());
        Assert.False(screen.Shows("Sure?"));
    }

    [AvaloniaFact]
    public async Task An_overlay_in_the_page_finds_its_window_by_present_is_open_and_trigger()
    {
        var alert = new AvonicAlert { Header = "Sure?", Trigger = "Ask" };
        var ask = new AvonicButton { Name = "Ask", Content = "Ask" };
        var page = new StackPanel { Children = { ask, alert } };
        var names = new NameScope();
        names.Register("Ask", ask);
        NameScope.SetNameScope(page, names);
        using var screen = new Screen(page);

        await alert.Present();
        Assert.True(screen.Shows("Sure?"));
        await alert.Dismiss();

        alert.IsOpen = true;
        await Screen.Until(() => screen.Shows("Sure?"));
        alert.IsOpen = false;
        await Screen.Until(() => !screen.Shows("Sure?"));

        screen.Click(ask);
        await Screen.Until(() => screen.Shows("Sure?"));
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
