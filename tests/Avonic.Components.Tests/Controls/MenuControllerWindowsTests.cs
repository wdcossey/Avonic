using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avonic.Components.Controls;
using static Avonic.Components.Tests.Controls.AvonicMenuTests;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// <c>menuController</c> is one per document in Ionic, so <see cref="MenuController"/> keeps menus per window (#266, decided
/// 2026-12-01): one open at a time in each, a menu, a menu button and a toggle working with their own window's menus, and the
/// static calls going to the window activated last. Two headless windows, on one clock.
/// </summary>
public class MenuControllerWindowsTests
{
    private static void Activate(Stage stage)
    {
        stage.Window.Activate();
        Stage.Settle();
    }

    [AvaloniaFact]
    public void Each_Window_Keeps_Its_Own_Menu_Open()
    {
        // _setOpen closes a different open menu first: in Ionic only one in the same document.
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);
        a.Opened();
        b.Opened();
        Assert.True(a.Menu.IsOpen());
        Assert.True(b.Menu.IsOpen());
        Assert.Same(a.Menu, MenuController.GetOpenIn(a.Window));
        Assert.Same(b.Menu, MenuController.GetOpenIn(b.Window));
    }

    [AvaloniaFact]
    public void A_Menu_Animating_In_One_Window_Does_Not_Hold_Another_Windows()
    {
        // _setOpen refuses while isAnimating(): the document's menus, here the window's.
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);
        var opening = a.Menu.Open();
        Stage.Settle();
        Assert.False(opening.IsCompleted);
        var other = b.Menu.Open();
        a.After(Done);
        Assert.True(opening.IsCompleted && opening.Result);
        Assert.True(other.IsCompleted && other.Result);
        Assert.True(b.Menu.IsOpen());
    }

    [AvaloniaFact]
    public void Calls_By_Side_Id_Or_None_Go_To_The_Window_Activated_Last()
    {
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);

        Activate(b);
        Assert.Same(b.Menu, MenuController.Get());
        Assert.Same(b.Menu, MenuController.Get("start"));
        Assert.Null(MenuController.Get("a"));
        Assert.Equal([b.Menu], MenuController.GetMenus());

        Activate(a);
        Assert.Same(a.Menu, MenuController.Get("start"));
        var opened = MenuController.Open("start");
        a.After(Done);
        Assert.True(opened.Result);
        Assert.True(a.Menu.IsOpen());
        Assert.False(b.Menu.IsOpen());
        Assert.True(MenuController.IsOpen());
        Assert.Same(a.Menu, MenuController.GetOpen());

        // Close() with no menu closes the active window's open menu, not another's.
        b.Opened();
        Activate(b);
        var closed = MenuController.Close();
        a.After(Done);
        Assert.True(closed.Result);
        Assert.False(b.Menu.IsOpen());
        Assert.True(a.Menu.IsOpen());
    }

    [AvaloniaFact]
    public void A_Menu_Button_Toggles_And_Shows_For_Its_Own_Windows_Menu()
    {
        // menu-button.js: menuController.get(menu) from its own document, for its visibility and its toggle.
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);
        var inA = new AvonicMenuButton { Menu = "start" };
        a.Root.Children.Add(inA);
        Stage.Settle();
        Activate(b);

        ((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(inA)).Invoke();
        a.After(Done);
        Assert.True(a.Menu.IsOpen());
        Assert.False(b.Menu.IsOpen());

        // A window with no menu: its button hides, though the other window has a start menu.
        using var lone = new Stage(clock: a.Clock, attach: false);
        var inLone = new AvonicMenuButton { Menu = "start" };
        lone.Window.Content = inLone;
        Stage.Settle();
        Assert.True(inA.IsVisible);
        Assert.False(inLone.IsVisible);
    }

    [AvaloniaFact]
    public void A_Menu_Toggle_Toggles_And_Shows_For_Its_Own_Windows_Menu()
    {
        // menu-toggle.js: menuController.get(menu) from its own document, for its visibility and its click.
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);
        var button = new Button { Content = "Open" };
        var inA = new AvonicMenuToggle { Menu = "start", Content = button };
        a.Root.Children.Add(inA);
        Stage.Settle();
        Activate(b);

        ((IInvokeProvider)ControlAutomationPeer.CreatePeerForElement(button)).Invoke();
        a.After(Done);
        Assert.True(a.Menu.IsOpen());
        Assert.False(b.Menu.IsOpen());

        using var lone = new Stage(clock: a.Clock, attach: false);
        var inLone = new AvonicMenuToggle { Menu = "start", Content = new Button { Content = "Open" } };
        lone.Window.Content = inLone;
        Stage.Settle();
        Assert.True(inA.IsVisible);
        Assert.False(inLone.IsVisible);
    }

    [AvaloniaFact]
    public void A_Swipe_Opens_A_Menu_While_Another_Windows_Is_Open()
    {
        // menu.js canStart: !!this.menuCtrl._getOpenSync(), the document's open menu.
        using var a = new Stage(m => m.MenuId = "a");
        using var b = new Stage(m => m.MenuId = "b", clock: a.Clock);
        a.Opened();
        Activate(a);
        Swipe(b, 10, 300, 20);
        b.After(Done);
        Assert.True(b.Menu.IsOpen());
        Assert.True(a.Menu.IsOpen());
    }

    [Fact]
    public void The_Window_Chosen_Is_An_Active_One_Then_The_One_Activated_Or_Given_A_Menu_Last()
    {
        // Headless, every shown window says it's active, so the choice is checked on its own.
        Assert.Equal("b", MenuController.Pick([("a", false, 5L), ("b", true, 1L), ("c", false, 9L)]));
        Assert.Equal("c", MenuController.Pick([("a", true, 5L), ("b", false, 7L), ("c", true, 6L)]));
        Assert.Equal("c", MenuController.Pick([("a", false, 5L), ("b", false, 7L), ("c", false, 8L)]));
        Assert.Null(MenuController.Pick(Array.Empty<(string, bool, long)>()));
    }
}
