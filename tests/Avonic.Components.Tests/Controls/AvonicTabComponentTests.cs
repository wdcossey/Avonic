using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Behaviors;
using static Avonic.Components.Tests.Controls.AvonicTabsCaptureTests;
using static Avonic.Components.Tests.Controls.AvonicTabsTests;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// ion-tab's <c>component</c> (A2): the forms an <see cref="AvonicNav"/>'s page has, and a component that comes once its tab is
/// shown (#456). From <c>prepareLazyLoaded</c> in <c>tab.js</c>, which attaches it once, and again only if that failed.
/// </summary>
public class AvonicTabComponentTests
{
    private const string Failed = "[ion-tab] - Exception in prepareLazyLoaded";

    private sealed class HomePage : Border
    {
        public static int Built;

        public HomePage() => Built++;
    }

    private sealed class HomeViewModel;

    public enum Form
    {
        Control,
        Type,
        Factory,
        ViewModel,
    }

    private static object Make(Form form) => form switch
    {
        Form.Control => new HomePage(),
        Form.Type => typeof(HomePage),
        Form.Factory => (Func<Control>)(() => new HomePage()),
        _ => new HomeViewModel(),
    };

    private static AvonicTabs TabsWithTemplate(params Control[] tabs)
    {
        var host = new AvonicTabs { Content = new Panel() };
        ((Panel)host.Content).Children.AddRange(tabs);
        host.DataTemplates.Add(new FuncDataTemplate<HomeViewModel>((_, _) => new HomePage()));
        return host;
    }

    // Ionic builds what its delegate takes, once, the first time the tab is active, with class ion-page.
    [AvaloniaTheory]
    [InlineData(Form.Control)]
    [InlineData(Form.Type)]
    [InlineData(Form.Factory)]
    [InlineData(Form.ViewModel)]
    public void A2_Every_Form_Is_Built_At_The_First_Selection_And_Kept(Form form)
    {
        var component = Make(form);
        var made = form == Form.Control ? 0 : 1;
        HomePage.Built = 0;
        var lazy = new AvonicTab { Tab = "lazy", Component = component };
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        tabs.DataContext = "outer";
        using var log = new ErrorLog();
        using var scene = new Scene(tabs);
        Assert.Equal(0, HomePage.Built);
        Assert.Null(lazy.Content);

        tabs.Select("lazy");
        var page = Assert.IsType<HomePage>(lazy.Content);
        Assert.Contains("ion-page", page.Classes);
        Assert.DoesNotContain("ion-page", lazy.Classes);

        // A view model is its page's DataContext; the others inherit the tab's.
        Assert.Same(form == Form.ViewModel ? component : "outer", page.DataContext);

        tabs.Select("first");
        tabs.Select("lazy");
        Assert.Same(page, lazy.Content);
        Assert.Equal(made, HomePage.Built);
        Assert.Equal(0, log.Logged(Failed));
    }

    // The bug: the first tab is selected before its binding has a value, and nothing looked again.
    [AvaloniaTheory]
    [InlineData(Form.Control, true)]
    [InlineData(Form.Control, false)]
    [InlineData(Form.Type, true)]
    [InlineData(Form.Type, false)]
    [InlineData(Form.Factory, true)]
    [InlineData(Form.Factory, false)]
    [InlineData(Form.ViewModel, true)]
    [InlineData(Form.ViewModel, false)]
    public void A2_The_First_Tabs_Bound_Component_Shows(Form form, bool contextBeforeShown)
    {
        var context = new { Home = Make(form) };
        var made = form == Form.Control ? 0 : 1;
        HomePage.Built = 0;
        var first = new AvonicTab { Tab = "first" };
        first.Bind(AvonicTab.ComponentProperty, new Binding("Home"));
        var tabs = TabsWithTemplate(first, Page("second", "Second"));
        using var log = new ErrorLog();
        var window = new Window { Width = 390, Height = 844, Content = tabs };
        try
        {
            if (contextBeforeShown)
            {
                window.DataContext = context;
            }

            window.Show();
            Settle();
            window.DataContext = context;
            Settle();

            var page = Assert.IsType<HomePage>(first.Content);
            Assert.True(page.IsEffectivelyVisible);
            Assert.Contains("ion-page", page.Classes);
            Assert.DoesNotContain("ion-page", first.Classes);

            tabs.Select("second");
            tabs.Select("first");
            Assert.Same(page, first.Content);
            Assert.Equal(made, HomePage.Built);
            Assert.Equal(0, log.Logged(Failed));
        }
        finally
        {
            window.Close();
        }
    }

    // The other way the README shows: a tab's Content through a data template is made when the tab is first shown too, and kept.
    [AvaloniaFact]
    public void A2_Bound_Content_Is_Built_When_Its_Tab_Is_First_Shown_And_Follows_The_Binding()
    {
        HomePage.Built = 0;
        var lazy = new AvonicTab { Tab = "lazy" };
        lazy.Bind(ContentControl.ContentProperty, new Binding("Home"));
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        var home = new HomeViewModel();
        tabs.DataContext = new { Home = home };
        using var scene = new Scene(tabs);
        Assert.Equal(0, HomePage.Built);

        tabs.Select("lazy");
        Settle();
        var page = Assert.Single(lazy.GetVisualDescendants().OfType<HomePage>());
        Assert.Same(home, page.DataContext);
        Assert.Contains("ion-page", lazy.Classes);

        tabs.Select("first");
        Settle();
        tabs.Select("lazy");
        Settle();
        Assert.Same(page, Assert.Single(lazy.GetVisualDescendants().OfType<HomePage>()));
        Assert.Equal(1, HomePage.Built);

        var next = new HomeViewModel();
        tabs.DataContext = new { Home = next };
        Settle();
        Assert.Same(next, Assert.Single(lazy.GetVisualDescendants().OfType<HomePage>()).DataContext);
    }

    // loadPromise is kept, and nothing watches component.
    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void A2_Once_Its_Page_Is_Made_A_New_Component_Changes_Nothing(bool whileActive)
    {
        HomePage.Built = 0;
        var lazy = new AvonicTab { Tab = "lazy", Component = new HomeViewModel() };
        var tabs = TabsWithTemplate(lazy, Page("other", "Other"));
        using var scene = new Scene(tabs);
        var page = Assert.IsType<HomePage>(lazy.Content);

        foreach (var component in new object?[] { new HomeViewModel(), null, typeof(Border) })
        {
            if (!whileActive)
            {
                tabs.Select("other");
            }

            lazy.Component = component;
            tabs.Select("lazy");
            Assert.Same(page, lazy.Content);
        }

        // Nor is it made again when the app takes the page out.
        lazy.Content = null;
        tabs.Select("other");
        tabs.Select("lazy");
        Assert.Null(lazy.Content);
        Assert.Equal(1, HomePage.Built);
    }

    [AvaloniaFact]
    public void A2_A_Component_Changed_Before_Its_Tab_Is_Shown_Builds_Only_The_Last()
    {
        HomePage.Built = 0;
        var lazy = new AvonicTab { Tab = "lazy", Component = typeof(HomePage) };
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        using var scene = new Scene(tabs);

        lazy.Component = null;
        lazy.Component = typeof(Panel);
        Assert.Null(lazy.Content);
        tabs.Select("lazy");

        Assert.IsType<Panel>(lazy.Content);
        Assert.Equal(0, HomePage.Built);
    }

    [AvaloniaFact]
    public void A2_A_Late_Component_Leaves_Inline_Content()
    {
        HomePage.Built = 0;
        var both = new AvonicTab { Tab = "both", Content = "Inline" };
        using var scene = new Scene(TabsWithTemplate(both));

        both.Component = typeof(HomePage);

        Assert.Equal("Inline", both.Content);
        Assert.Equal(0, HomePage.Built);
    }

    // A failure clears loadPromise, so the next activation tries again; so does a component that comes while the tab is shown.
    [AvaloniaFact]
    public void A2_A_Factory_That_Throws_Is_Tried_Once_Each_Time()
    {
        var calls = 0;
        var fail = true;
        Func<Control> flaky = () => ++calls > 0 && fail ? throw new InvalidOperationException("Not now") : new HomePage();
        var lazy = new AvonicTab { Tab = "lazy", Component = flaky };
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        using var log = new ErrorLog();
        using var scene = new Scene(tabs);

        lazy.SetActive();
        Assert.Equal(1, calls);
        Assert.Equal(1, log.Logged(Failed));
        Assert.Null(lazy.Content);

        fail = false;
        tabs.Select("lazy");
        lazy.SetActive();
        Assert.Equal(2, calls);
        Assert.IsType<HomePage>(lazy.Content);
        Assert.Equal(1, log.Logged(Failed));
    }

    // A detached tab's templates aren't found until it's back.
    [AvaloniaFact]
    public void A2_A_View_Model_That_Comes_While_Its_Shown_Tab_Is_Out_Of_The_Tree_Shows_When_Its_Back()
    {
        var lazy = new AvonicTab { Tab = "lazy" };
        var tabs = TabsWithTemplate(lazy);
        var root = new Panel { Children = { tabs } };
        using var log = new ErrorLog();
        using var scene = new Scene(root);

        root.Children.Clear();
        lazy.Component = new HomeViewModel();
        Assert.Null(lazy.Content);
        root.Children.Add(tabs);
        Settle();

        Assert.IsType<HomePage>(lazy.Content);
        Assert.Equal(0, log.Logged(Failed));
    }

    [AvaloniaFact]
    public void A2_A_Component_After_One_That_Failed_Shows_At_Once()
    {
        var lazy = new AvonicTab { Tab = "lazy", Component = typeof(string) };
        using var log = new ErrorLog();
        using var scene = new Scene(TabsWithTemplate(lazy));
        Assert.Equal(1, log.Logged(Failed));
        Assert.Null(lazy.Content);

        lazy.Component = typeof(HomePage);

        Assert.IsType<HomePage>(lazy.Content);
    }

    [AvaloniaFact]
    public void A2_A_View_Model_With_No_Template_Is_Logged_And_Tried_Again()
    {
        var lazy = new AvonicTab { Tab = "lazy", Component = new HomeViewModel() };
        var tabs = new AvonicTabs { Content = new Panel { Children = { lazy, Page("other", "Other") } } };
        using var log = new ErrorLog();
        using var scene = new Scene(tabs);
        Assert.Equal(1, log.Logged(Failed));
        Assert.Null(lazy.Content);

        tabs.DataTemplates.Add(new FuncDataTemplate<HomeViewModel>((_, _) => new HomePage()));
        tabs.Select("other");
        tabs.Select("lazy");

        Assert.IsType<HomePage>(lazy.Content);
    }

    // A method called before the load runs at it: the templates are found from the tree.
    [AvaloniaFact]
    public void A2_A_View_Model_In_A_Tab_Selected_Before_The_Load_Waits_For_Its_Template()
    {
        HomePage.Built = 0;
        var lazy = new AvonicTab { Tab = "lazy", Component = new HomeViewModel() };
        var tabs = new AvonicTabs { Content = new Panel { Children = { Page("first", "First"), lazy } } };
        using var log = new ErrorLog();
        tabs.Select("lazy");
        Assert.Null(lazy.Content);

        var root = new Panel { Children = { tabs } };
        root.DataTemplates.Add(new FuncDataTemplate<HomeViewModel>((_, _) => new HomePage()));
        using var scene = new Scene(root);

        Assert.IsType<HomePage>(lazy.Content);
        Assert.Equal(1, HomePage.Built);
        Assert.Equal(0, log.Logged(Failed));
    }

    [AvaloniaFact]
    public void A2_A_Component_Whose_Construction_Activates_Its_Tab_Is_Built_Once()
    {
        var calls = 0;
        var lazy = new AvonicTab { Tab = "lazy" };
        lazy.Component = (Func<Control>)(() =>
        {
            if (++calls < 5)
            {
                lazy.SetActive();
            }

            return new HomePage();
        });
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        using var scene = new Scene(tabs);

        tabs.Select("lazy");

        Assert.Equal(1, calls);
        Assert.IsType<HomePage>(lazy.Content);
    }

    // setActive: await prepareLazyLoaded(), then active = true.
    [AvaloniaFact]
    public void A3_SetActive_Builds_The_Component_Before_The_Tab_Is_Active()
    {
        var lazy = new AvonicTab { Tab = "lazy", Component = typeof(HomePage) };
        using var scene = new Scene(TabsWithTemplate(Page("first", "First"), lazy));
        object? heard = null;
        lazy.PropertyChanged += (_, e) =>
        {
            if (e.Property == AvonicTab.IsActiveProperty)
            {
                heard = lazy.Content;
            }
        };

        lazy.SetActive();

        Assert.IsType<HomePage>(heard);
    }

    // A view locator can keep one view for each type: the tab that shows it keeps its view model.
    [AvaloniaFact]
    public void A2_A_View_Another_Tab_Shows_Is_Left_As_It_Is()
    {
        var view = new HomePage();
        var home = new HomeViewModel();
        var first = new AvonicTab { Tab = "first", Component = home };
        var second = new AvonicTab { Tab = "second", Component = new HomeViewModel() };
        var tabs = new AvonicTabs { Content = new Panel { Children = { first, second } } };
        tabs.DataTemplates.Add(new FuncDataTemplate<HomeViewModel>((_, _) => view));
        using var log = new ErrorLog();
        using var scene = new Scene(tabs);

        tabs.Select("second");

        Assert.Null(second.Content);
        Assert.Equal(1, log.Logged(Failed));
        Assert.Same(home, view.DataContext);
    }

    // A DOM element would move; a control has to leave its parent first, as the nav's page has.
    [AvaloniaFact]
    public void A2_A_Control_That_Is_Elsewhere_In_The_Tree_Is_Logged_And_Tried_Again()
    {
        var page = new HomePage();
        var lazy = new AvonicTab { Tab = "lazy", Component = page };
        var tabs = TabsWithTemplate(Page("first", "First"), lazy);
        var elsewhere = new Border { Child = page };
        using var log = new ErrorLog();
        using var scene = new Scene(new Grid { Children = { tabs, elsewhere } });

        tabs.Select("lazy");
        Assert.Null(lazy.Content);
        Assert.DoesNotContain("ion-page", page.Classes);
        Assert.Equal(1, log.Logged(Failed));

        elsewhere.Child = null;
        tabs.Select("first");
        tabs.Select("lazy");
        Assert.Same(page, lazy.Content);
    }
}
