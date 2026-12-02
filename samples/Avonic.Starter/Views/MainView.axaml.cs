using Avalonia.Controls;
using Avonic.Components.Controls;

namespace Avonic.Starter.Views;

public partial class MainView : UserControl
{
    /// <summary>The tabs, in the tab bar's order.</summary>
    public static IReadOnlyList<string> TabNames { get; } = ["home", "tasks", "settings"];

    public MainView() => InitializeComponent();

    /// <summary>The tabs, for a page to change tab, and the tests.</summary>
    public AvonicTabs AppTabs => Tabs;

    /// <summary>The tasks tab's nav, whose root is the list.</summary>
    public AvonicNav Tasks => TasksNav;

    /// <summary>The settings tab's nav, whose root is the settings page.</summary>
    public AvonicNav Settings => SettingsNav;
}
