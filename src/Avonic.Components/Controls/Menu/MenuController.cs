using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avonic.Components.Overlays;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic's <c>menuController</c> (<c>utils/menu-controller</c>): the menus that are attached, in the order they were, one open at a
/// time, the animation for each <see cref="MenuType"/>, and the back button for an open menu. Ionic's is one per document, so its
/// menus are kept per <see cref="TopLevel"/>, a window: one open at a time in each, and a menu, a menu button or a toggle works
/// with the menus of its own window. A call here, by side, id or none, is for the active window's menus, or with none active,
/// those of the window that was last active or last had a menu attached. The animations registered are the process's.
/// See <c>docs/components/ion-menu/README.md</c>.
/// </summary>
/// <remarks>
/// Ionic's methods are async because they wait for every <c>ion-menu</c> in the document to be ready; a menu here is ready once it's
/// attached, so the ones that only read are synchronous. <see cref="Open"/>, <see cref="Close"/> and <see cref="Toggle"/> complete
/// when the menu's animation does.
/// </remarks>
public static class MenuController
{
    // Each window's menus, in the order they were attached, and when it was last active or had one attached.
    private static readonly ConditionalWeakTable<TopLevel, Registry> s_registries = new();
    private static long s_clock;
    private static readonly Dictionary<MenuType, MenuAnimationBuilder> s_animations = new()
    {
        [MenuType.Reveal] = MenuAnimations.Reveal,
        [MenuType.Push] = MenuAnimations.Push,
        [MenuType.Overlay] = MenuAnimations.Overlay,
    };

    // The top levels the back button is listened to on: Ionic's one listener on the document, one per window here.
    private static readonly ConditionalWeakTable<TopLevel, object> s_listening = new();

    /// <summary>
    /// Ionic's <c>ionMenuChange</c>, which <c>ion-menu-button</c> and <c>ion-menu-toggle</c> listen to on <c>body</c>: a menu's
    /// <c>disabled</c> changed, or it loaded or was attached again. Internal, as Ionic's event is.
    /// </summary>
    internal static event EventHandler? MenuChanged;

    /// <summary>Ionic <c>open(menu)</c>: opens the menu <see cref="Get"/> finds. False if there's none, or it didn't open.</summary>
    public static Task<bool> Open(string? menu = null) =>
        Find(Menus(Active()), menu, logOnMultipleSideMenus: true) is { } found ? found.Open() : Task.FromResult(false);

    /// <summary>Ionic <c>close(menu)</c>: closes the menu <see cref="Get"/> finds, or with none given, the open one.</summary>
    public static Task<bool> Close(string? menu = null)
    {
        var menus = Menus(Active());
        return (menu is not null ? Find(menus, menu, logOnMultipleSideMenus: true) : menus.Find(m => m.IsOpenState)) is { } found
            ? found.Close()
            : Task.FromResult(false);
    }

    /// <summary>Ionic <c>toggle(menu)</c>: opens or closes the menu <see cref="Get"/> finds.</summary>
    public static Task<bool> Toggle(string? menu = null) => ToggleIn(Active(), menu);

    /// <summary>Ionic <c>enable(shouldEnable, menu)</c>: sets the menu's <see cref="Avalonia.Input.InputElement.IsEnabled"/>, and returns it.</summary>
    public static AvonicMenu? Enable(bool shouldEnable, string? menu = null)
    {
        var found = Get(menu);
        found?.SetCurrentValue(InputElement.IsEnabledProperty, shouldEnable);
        return found;
    }

    /// <summary>Ionic <c>swipeGesture(shouldEnable, menu)</c>: sets the menu's <see cref="AvonicMenu.MenuSwipeGesture"/>, and returns it.</summary>
    public static AvonicMenu? SwipeGesture(bool shouldEnable, string? menu = null)
    {
        var found = Get(menu);
        found?.SetCurrentValue(AvonicMenu.MenuSwipeGestureProperty, shouldEnable);
        return found;
    }

    /// <summary>Ionic <c>isOpen(menu)</c>: whether that menu is open, or with none given, whether any of the window's is.</summary>
    public static bool IsOpen(string? menu = null) =>
        menu is not null ? Get(menu) is { } found && found.IsOpen() : GetOpen() is not null;

    /// <summary>Ionic <c>isEnabled(menu)</c>: whether the menu <see cref="Get"/> finds is enabled.</summary>
    public static bool IsEnabled(string? menu = null) => Get(menu) is { } found && found.IsEnabled;

    /// <summary>
    /// Ionic <c>get(menu)</c>. <c>start</c> or <c>end</c>: the first enabled menu on that side, else the first on that side. Any other
    /// string: the menu whose <see cref="AvonicMenu.MenuId"/> it is, or none. Null: the first enabled menu, else the first.
    /// </summary>
    public static AvonicMenu? Get(string? menu = null) => Find(Menus(Active()), menu, logOnMultipleSideMenus: false);

    /// <summary>Ionic <c>getOpen()</c>: the window's open menu, or null.</summary>
    public static AvonicMenu? GetOpen() => GetOpenIn(Active());

    /// <summary>Ionic <c>getMenus()</c>: the window's menus that are attached and registered, in the order they were.</summary>
    public static IReadOnlyList<AvonicMenu> GetMenus() => Menus(Active()).ToArray();

    /// <summary>Ionic <c>isAnimating()</c>: whether any of the window's menus is opening or closing.</summary>
    public static bool IsAnimating() => IsAnimatingIn(Active());

    /// <summary>
    /// Ionic <c>registerAnimation(name, animation)</c>: the animation a menu of <paramref name="type"/> makes from now on, when it
    /// makes one: at its next open or close after a change of its type, side or width.
    /// </summary>
    public static void RegisterAnimation(MenuType type, MenuAnimationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        s_animations[type] = builder;
    }

    /// <summary>
    /// What a menu button's or a toggle's click does: <see cref="Toggle"/>, whose failure (a type with no animation, a builder that
    /// throws) is logged, as Ionic's unhandled rejection shows in the console, rather than left in a task nobody observes.
    /// </summary>
    internal static void ToggleFromClick(string? menu, Visual source) => _ = LogFailure(ToggleIn(WindowOf(source), menu), source);

    /// <summary>Ionic <c>get(menu)</c>, among the menus of <paramref name="source"/>'s window: what a menu button and a toggle show for.</summary>
    internal static AvonicMenu? GetIn(Visual source, string? menu) => Find(Menus(WindowOf(source)), menu, logOnMultipleSideMenus: false);

    /// <summary>
    /// The window <paramref name="visual"/> is in, as a document: its top level, or for a desktop popup (a flyout, a context menu),
    /// the window the popup belongs to, as the overlays, the grid's breakpoints and the split pane read it.
    /// </summary>
    internal static TopLevel? WindowOf(Visual visual) => Window(TopLevel.GetTopLevel(visual));

    /// <summary>A top level as the window it belongs to: a desktop popup's parent, up to a window.</summary>
    private static TopLevel? Window(TopLevel? topLevel)
    {
        while (topLevel is PopupRoot { ParentTopLevel: { } parent })
        {
            topLevel = parent;
        }

        return topLevel;
    }

    private static Task<bool> ToggleIn(TopLevel? topLevel, string? menu) =>
        Find(Menus(topLevel), menu, logOnMultipleSideMenus: true) is { } found ? found.Toggle() : Task.FromResult(false);

    private static async Task LogFailure(Task<bool> task, object source)
    {
        try
        {
            await task;
        }
        catch (Exception ex)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(source, "[MenuController] - The menu couldn't toggle: {Error}", ex.Message);
        }
    }

    private static AvonicMenu? Find(List<AvonicMenu> menus, string? menu, bool logOnMultipleSideMenus)
    {
        if (menu is "start" or "end")
        {
            // There could be more than one menu on the same side, so first the enabled one.
            var side = menu == "start" ? MenuSide.Start : MenuSide.End;
            var onSide = menus.FindAll(m => m.Side == side);
            var enabled = onSide.FindAll(m => m.IsEnabled);
            var candidates = enabled.Count >= 1 ? enabled : onSide;
            if (candidates.Count >= 1)
            {
                if (candidates.Count > 1 && logOnMultipleSideMenus)
                {
                    Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(null,
                        "[MenuController] - Queried for a menu on the \"{Side}\" side, but {Count} menus were found. The first menu reference will be used. If this is not the behavior you want then pass the MenuId of the menu instead of its side.",
                        menu, candidates.Count);
                }

                return candidates[0];
            }
        }
        else if (menu is not null)
        {
            return menus.Find(m => m.MenuId == menu);
        }

        return menus.Find(m => m.IsEnabled) ?? (menus.Count > 0 ? menus[0] : null);
    }

    private static readonly List<AvonicMenu> s_none = [];

    // A popup's top level reads its window's menus, so a menu's swipe, a nav's back and a button agree wherever they are.
    private static List<AvonicMenu> Menus(TopLevel? topLevel) =>
        Window(topLevel) is { } window && s_registries.TryGetValue(window, out var registry) ? registry.Menus : s_none;

    /// <summary>
    /// The window a call to the controller is for, among those with a menu: an active one before one that isn't, and between
    /// them, the one activated last or given a menu last (several can say they're active as the focus moves; headless, every
    /// shown window does). On a phone there's one.
    /// </summary>
    internal static TopLevel? Active()
    {
        var windows = new List<(TopLevel Window, bool IsActive, long Stamp)>();
        foreach (var (topLevel, registry) in s_registries)
        {
            if (registry.Menus.Count > 0)
            {
                windows.Add((topLevel, topLevel is WindowBase { IsActive: true }, registry.Stamp));
            }
        }

        return Pick(windows);
    }

    /// <summary><see cref="Active"/>'s choice: active first, then the latest stamp.</summary>
    internal static T? Pick<T>(IEnumerable<(T Window, bool IsActive, long Stamp)> windows)
        where T : class
    {
        T? latest = null;
        var stamp = long.MinValue;
        var active = false;
        foreach (var (window, isActive, windowStamp) in windows)
        {
            if ((isActive && !active) || (isActive == active && windowStamp > stamp))
            {
                (latest, stamp, active) = (window, windowStamp, isActive);
            }
        }

        return latest;
    }

    // ── Internal: what the menus call ─────────────────────────────────────────────────────────

    /// <summary>Ionic <c>_register</c>: once, at the end of its window's list. Returns the window, a popup's own.</summary>
    internal static TopLevel Register(AvonicMenu menu, TopLevel topLevel)
    {
        topLevel = Window(topLevel)!;
        var registry = s_registries.GetValue(topLevel, Watch);
        if (!registry.Menus.Contains(menu))
        {
            registry.Menus.Add(menu);
        }

        registry.Stamp = ++s_clock;
        ListenForBack(topLevel);
        return topLevel;
    }

    /// <summary>Ionic <c>_unregister</c>, from the window it was registered in.</summary>
    internal static void Unregister(AvonicMenu menu, TopLevel? topLevel)
    {
        if (topLevel is not null && s_registries.TryGetValue(topLevel, out var registry))
        {
            registry.Menus.Remove(menu);
        }
    }

    // A window's registry, stamped each time the window is activated.
    private static Registry Watch(TopLevel topLevel)
    {
        var registry = new Registry();
        if (topLevel is WindowBase window)
        {
            var weak = new WeakReference<Registry>(registry);
            window.Activated += (_, _) =>
            {
                if (weak.TryGetTarget(out var target))
                {
                    target.Stamp = ++s_clock;
                }
            };
        }

        return registry;
    }

    /// <summary>Raises <see cref="MenuChanged"/>: Ionic's <c>ionMenuChange</c>, from <paramref name="menu"/>.</summary>
    internal static void RaiseMenuChanged(AvonicMenu menu) => MenuChanged?.Invoke(menu, EventArgs.Empty);

    /// <summary>Ionic <c>_getOpenSync</c>, for one top level: the open menu in it.</summary>
    internal static AvonicMenu? GetOpenIn(TopLevel? topLevel) => Menus(topLevel).Find(m => m.IsOpenState);

    /// <summary>Ionic <c>isAnimating()</c>, for one top level.</summary>
    internal static bool IsAnimatingIn(TopLevel? topLevel) => Menus(topLevel).Exists(m => m.IsMenuAnimating);

    /// <summary>
    /// Ionic <c>_setOpen</c>, among the menus of the menu's window: nothing while one of them is animating; to open, a different
    /// open one is closed first, at once.
    /// </summary>
    internal static async Task<bool> SetOpen(AvonicMenu menu, bool shouldOpen, bool animated, string? role)
    {
        if (IsAnimatingIn(menu.RegisteredIn))
        {
            return false;
        }

        if (shouldOpen && GetOpenIn(menu.RegisteredIn) is { } opened && !ReferenceEquals(opened, menu))
        {
            await opened.SetOpen(false, false);
        }

        return await menu.SetOpenCore(shouldOpen, animated, role);
    }

    /// <summary>Ionic <c>_createAnimation(type, menu)</c>: the registered builder's animation.</summary>
    /// <exception cref="InvalidOperationException">No animation is registered for the type, as Ionic throws for <c>undefined</c>.</exception>
    internal static Avonic.Components.Animation.AvonicAnimation CreateAnimation(MenuType? type, MenuAnimationContext menu) =>
        type is { } t && s_animations.TryGetValue(t, out var builder)
            ? builder(menu)
            : throw new InvalidOperationException("animation not registered");

    /// <summary>
    /// The controller's <c>ionBackButton</c> listener, on <paramref name="topLevel"/>: an open menu there registers at
    /// <see cref="HardwareBackButton.MenuBackButtonPriority"/> to close itself, and the press waits for the close. With no
    /// <see cref="AvonicApp"/> to raise it, as an overlay does, the back request itself closes it, unless an overlay that dismisses on
    /// back is presented, which takes the request at its higher priority.
    /// </summary>
    private static void ListenForBack(TopLevel topLevel)
    {
        if (s_listening.TryGetValue(topLevel, out _))
        {
            return;
        }

        s_listening.Add(topLevel, new object());
        HardwareBackButton.AddOwnListener(topLevel, (_, e) =>
        {
            if (GetOpenIn(topLevel) is { } open)
            {
                e.Register(HardwareBackButton.MenuBackButtonPriority, _ => open.Close());
            }
        });
        topLevel.AddHandler(TopLevel.BackRequestedEvent, (_, e) =>
        {
            if (HardwareBackButton.IsStarted(topLevel) || !AvonicConfig.HardwareBackButton
                || OverlayHost.BackTargetIn(topLevel) is { BackdropDismissEnabled: true })
            {
                return;
            }

            if (GetOpenIn(topLevel) is { } open)
            {
                e.Handled = true;
                open.LogCloseFault(open.Close());
            }
        });
    }

    private sealed class Registry
    {
        public List<AvonicMenu> Menus { get; } = [];

        public long Stamp { get; set; }
    }
}
