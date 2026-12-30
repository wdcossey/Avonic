using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;

namespace Avonic.Components.Overlays;

/// <summary>
/// Where a <see cref="TopLevel"/>'s overlays are, as Ionic appends them to <c>ion-app</c>: a panel in its
/// <see cref="OverlayLayer"/>, the layer's size, holding them in the order they were attached, which is Ionic's document order.
/// It has Ionic's three document listeners: Escape, the hardware back button and the focus trap. While an <see cref="AvonicApp"/>
/// is in the top level, the host takes its font, text colour and direction, which an overlay inherits, and its resources, as
/// Ionic's inherit the document's text and <c>ion-app</c>'s variables; with none, the top level's, Avalonia's defaults. See
/// <c>docs/infra/overlays/PLAN.md</c>.
/// </summary>
internal sealed class OverlayHost : Panel
{
    private static readonly ConditionalWeakTable<TopLevel, OverlayHost> s_hosts = new();

    private readonly TopLevel _topLevel;
    private readonly OverlayLayer _layer;

    private OverlayHost(TopLevel topLevel, OverlayLayer layer)
    {
        _topLevel = topLevel;
        _layer = layer;
        layer.PropertyChanged += OnLayerPropertyChanged;
        topLevel.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble);
        topLevel.AddHandler(TopLevel.BackRequestedEvent, OnBackRequested);
        HardwareBackButton.AddOwnListener(topLevel, OnIonBackButton);
        topLevel.AddHandler(GotFocusEvent, OnGotFocus, RoutingStrategies.Bubble, handledEventsToo: true);
        topLevel.TemplateApplied += OnTopLevelTemplateApplied;
    }

    private void OnLayerPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == BoundsProperty)
        {
            InvalidateMeasure();
        }
    }

    /// <summary>
    /// The top level's template applied again (a new theme, or a <c>ControlTheme</c> of its own), which gives it a new overlay
    /// layer: its overlays move there at once, in a new host, as nothing dismissed them, rather than wait out of the tree for the
    /// next present (#344).
    /// </summary>
    private void OnTopLevelTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (OverlayLayer.GetOverlayLayer(_topLevel) is { } layer && layer != _layer)
        {
            For(_topLevel);
        }
    }

    /// <summary>
    /// Ends this host, on a layer the top level no longer has, for <paramref name="next"/>, on the one it has now (#344): its
    /// listeners on the top level and the layer go, so that it no longer answers Escape, back or focus, nor lives as long as the
    /// top level; it stops following the app; and its overlays, presented or on their way out, move to <paramref name="next"/>, in
    /// their order, keeping their indexes, as nothing dismissed them, with the focus the top one had.
    /// </summary>
    private void ReplaceWith(OverlayHost next)
    {
        _layer.PropertyChanged -= OnLayerPropertyChanged;
        _topLevel.RemoveHandler(KeyDownEvent, OnKeyDown);
        _topLevel.RemoveHandler(TopLevel.BackRequestedEvent, OnBackRequested);
        HardwareBackButton.RemoveOwnListener(_topLevel, OnIonBackButton);
        _topLevel.RemoveHandler(GotFocusEvent, OnGotFocus);
        _topLevel.TemplateApplied -= OnTopLevelTemplateApplied;
        Follow(null);

        foreach (var overlay in Children.OfType<AvonicOverlay>().ToList())
        {
            overlay.MoveTo(next);
        }

        _layer.Children.Remove(this);

        // Focus was lost as the old layer left the tree: it goes back to the top overlay that takes focus, where its trap last saw it,
        // or to the overlay itself, where its present puts it and where the scoped trap keeps no last focus.
        if (next.Focused is null && next.GetPresentedOverlay(o => o.StealsFocus) is { } top)
        {
            if (top.LastFocus is { } last && Contains(top, last))
            {
                last.Focus();
            }
            else
            {
                top.Focus();
            }
        }
    }

    /// <summary>
    /// A lifetime's <see cref="TopLevel"/>: a desktop's active window, else its main one; a single view's main view's (iOS, the
    /// browser, and Android when the app sets <c>MainView</c>); under Android's <c>MainViewFactory</c>, which leaves <c>MainView</c>
    /// null, the last top level to come that's still open, which is the current activity's.
    /// </summary>
    /// <remarks>
    /// Android's lifetime is both an <see cref="ISingleViewApplicationLifetime"/> and an <see cref="IActivityApplicationLifetime"/>,
    /// so a <c>MainView</c> it's given comes first, as it's the view every activity shows; while it's out of every top level, as
    /// when an activity is recreated, the last open is still the current activity's.
    /// </remarks>
    internal static TopLevel? TopLevelOf(IApplicationLifetime? lifetime) => lifetime switch
    {
        IClassicDesktopStyleApplicationLifetime desktop => desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow,
        ISingleViewApplicationLifetime { MainView: { } view } when TopLevel.GetTopLevel(view) is { } topLevel => topLevel,
        IActivityApplicationLifetime => OpenTopLevels.Last,
        _ => null,
    };

    /// <exception cref="InvalidOperationException">The top level's template has no <see cref="VisualLayerManager"/>.</exception>
    internal static OverlayHost For(TopLevel topLevel)
    {
        var layer = OverlayLayer.GetOverlayLayer(topLevel) ?? throw new InvalidOperationException(
            "An overlay is shown in the TopLevel's OverlayLayer, and this one has none: its template has no VisualLayerManager. " +
            "Every base theme's Window has one, so an app usually has one from its FluentTheme or SimpleTheme.");
        if (s_hosts.TryGetValue(topLevel, out var host) && host._layer == layer)
        {
            return host;
        }

        // A host left on a layer the top level no longer has (its template applied again) ends, and its overlays move to the new
        // one, before the new one looks for an app to follow, which mustn't be one in them.
        var old = host;
        host = new OverlayHost(topLevel, layer);
        s_hosts.AddOrUpdate(topLevel, host);
        layer.Children.Add(host);
        old?.ReplaceWith(host);
        host.FollowFirst(s_apps.TryGetValue(topLevel, out var apps) ? apps : null);
        return host;
    }

    internal TopLevel TopLevel => _topLevel;

    /// <summary>
    /// Ionic <c>getPresentedOverlay(document)</c> for <paramref name="topLevel"/>, without making it a host: the top overlay there, or
    /// null, toasts included. For what isn't an overlay and defers to one, as <c>ion-menu</c>'s focus trap does, as Ionic's; a back
    /// button defers to <see cref="BackTargetIn"/>, which skips toasts.
    /// </summary>
    internal static AvonicOverlay? PresentedOverlayIn(TopLevel topLevel) =>
        s_hosts.TryGetValue(topLevel, out var host) && host._layer == OverlayLayer.GetOverlayLayer(topLevel)
            ? host.GetPresentedOverlay()
            : null;

    /// <summary>Ionic's <c>document.querySelector('ion-modal.show-modal')</c>, for <paramref name="topLevel"/>: a modal is presented there.</summary>
    internal static bool IsModalPresentedIn(TopLevel topLevel) =>
        s_hosts.TryGetValue(topLevel, out var host) && host._layer == OverlayLayer.GetOverlayLayer(topLevel)
        && host.Children.OfType<AvonicModal>().Any(m => m.IsShown);

    internal void Attach(AvonicOverlay overlay)
    {
        if (!Children.Contains(overlay))
        {
            Children.Add(overlay);
        }
    }

    internal void Detach(AvonicOverlay overlay) => Children.Remove(overlay);

    /// <summary>
    /// Ionic <c>getPresentedOverlay</c>: the last attached that's showing (from its enter animation to the end of its dismiss),
    /// of those that <paramref name="filter"/> takes.
    /// </summary>
    internal AvonicOverlay? GetPresentedOverlay(Func<AvonicOverlay, bool>? filter = null) =>
        Children.OfType<AvonicOverlay>().LastOrDefault(o => o.IsShown && (filter is null || filter(o)));

    // ── The app's text: what an Ionic overlay inherits from ion-app and the document (#301) ─────────

    /// <summary>The apps attached in each top level, in the order they were attached.</summary>
    private static readonly ConditionalWeakTable<TopLevel, List<AvonicApp>> s_apps = new();

    /// <summary>
    /// What a page's text inherits, which the host takes from the app: the font, the text colour and the direction, as an Ionic
    /// overlay, appended to <c>ion-app</c> or left in its page, inherits them from the document. The theme variant too, apart, as
    /// it needs <see cref="LastThemeVariant"/>: an app can be in a <see cref="ThemeVariantScope"/>, which the host is outside of (#390).
    /// </summary>
    private static readonly AvaloniaProperty[] s_inherited =
    [
        TextElement.FontSizeProperty,
        TextElement.FontFamilyProperty,
        TextElement.FontWeightProperty,
        TextElement.FontStyleProperty,
        TextElement.FontStretchProperty,
        TextElement.ForegroundProperty,
        FlowDirectionProperty,
    ];

    private AvonicApp? _app;
    private IDisposable? _following;

    /// <summary>
    /// Called by <see cref="AvonicApp"/> while it's in <paramref name="topLevel"/>: the overlay host there, now or once it's made,
    /// follows the first app attached that's still there, so that an overlay's text is the app's, as Ionic's overlays are in
    /// <c>ion-app</c> or its document. Disposing it lets the host follow the next, or nothing, which leaves it the top level's.
    /// </summary>
    internal static IDisposable FollowApp(TopLevel topLevel, AvonicApp app)
    {
        var apps = s_apps.GetValue(topLevel, _ => []);
        apps.Add(app);
        Existing(topLevel)?.FollowFirst(apps);
        return new AppFollowed(topLevel, apps, app);
    }

    /// <summary>
    /// Follows the first of <paramref name="apps"/> that isn't in one of this host's overlays: an app in a presented overlay (with
    /// none in the window, or a second one) takes what it inherits from the host, so following it would go round, in its text and
    /// in each change of its resources.
    /// </summary>
    private void FollowFirst(IEnumerable<AvonicApp>? apps) => Follow(apps?.FirstOrDefault(a => !this.IsVisualAncestorOf(a)));

    /// <summary>The top level's host, if it has one in its current layer, without making one.</summary>
    private static OverlayHost? Existing(TopLevel topLevel) =>
        s_hosts.TryGetValue(topLevel, out var host) && host._layer == OverlayLayer.GetOverlayLayer(topLevel) ? host : null;

    private void Follow(AvonicApp? app)
    {
        if (ReferenceEquals(app, _app))
        {
            return;
        }

        _following?.Dispose();
        _following = null;
        _app = app;
        if (app is not null)
        {
            var resources = new AppResources(this, app);
            Resources.MergedDictionaries.Add(resources);
            _following = new Subscriptions(
            [
                .. s_inherited.Select(p => Bind(p, app.GetObservable(p))),
                Bind(ThemeVariantScope.ActualThemeVariantProperty, new LastThemeVariant(app)),
                new Unmerge(Resources, resources),
            ]);
        }
    }

    /// <summary>
    /// The app's resources, as the host's, so that a key an app sets on its <see cref="AvonicApp"/> (a brush in its
    /// <c>Resources</c>) reaches its overlays, as CSS variables set on <c>ion-app</c> reach the overlays in it. A lookup is the
    /// app's own, through its ancestors; what it doesn't find, the host's own ancestors still look for. A change of the app's
    /// resources is the host's.
    /// </summary>
    private sealed class AppResources : ResourceProvider, IDisposable
    {
        private readonly IResourceHost _host;
        private readonly AvonicApp _app;
        private bool _looking;
        private bool _passing;

        public AppResources(OverlayHost host, AvonicApp app)
        {
            _host = host;
            _app = app;
            _app.ResourcesChanged += OnAppResourcesChanged;
        }

        public override bool HasResources => true;

        public override bool TryGetResource(object key, ThemeVariant? theme, out object? value)
        {
            // An app inside an overlay would look through the host again.
            if (_looking)
            {
                value = null;
                return false;
            }

            _looking = true;
            try
            {
                return _app.TryFindResource(key, theme, out value);
            }
            finally
            {
                _looking = false;
            }
        }

        public void Dispose() => _app.ResourcesChanged -= OnAppResourcesChanged;

        /// <summary>
        /// Passes the app's change on to the host as the same change, its sequence number, not a new one: Avalonia's elements take a
        /// change once, so one from the window or the application, which reaches the host anyway, isn't taken twice by every
        /// overlay; only one that starts at the app (its own <c>Resources</c> or <c>Styles</c>) is new to the host. Not while it's
        /// passing one on: an app in the host would hear it again.
        /// </summary>
        private void OnAppResourcesChanged(object? sender, ResourcesChangedEventArgs e)
        {
            if (_passing)
            {
                return;
            }

            _passing = true;
            try
            {
                _host.NotifyHostedResourcesChanged(e);
            }
            finally
            {
                _passing = false;
            }
        }
    }

    private sealed class Unmerge(IResourceDictionary resources, AppResources provider) : IDisposable
    {
        public void Dispose()
        {
            resources.MergedDictionaries.Remove(provider);
            provider.Dispose();
        }
    }

    private sealed class AppFollowed(TopLevel topLevel, List<AvonicApp> apps, AvonicApp app) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                apps.Remove(app);

                // A host on a layer the top level no longer has follows nothing, whichever app is next.
                if (s_hosts.TryGetValue(topLevel, out var host))
                {
                    if (host == Existing(topLevel))
                    {
                        host.FollowFirst(apps);
                    }
                    else
                    {
                        host.Follow(null);
                    }
                }
            }
        }
    }

    /// <summary>The layer is a <c>Canvas</c>, which measures a child with no limit and gives it its desired size: the layer's.</summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = _layer.AvailableSize;
        base.MeasureOverride(size);
        return size;
    }

    /// <summary>
    /// In the top level: not on a layer its template no longer has, while the template it has now has none, as a new one with a
    /// layer would have replaced it (#344). Its overlays can't be seen then, so Escape, back and the focus trap leave them alone.
    /// </summary>
    private bool IsInTree => this.IsAttachedToVisualTree();

    /// <summary>
    /// The top overlay that Escape and back are for: the top one that isn't a toast. Ionic's listeners take every kind, so a toast
    /// on top, which has no <c>backdropDismiss</c>, stops them dismissing the overlay under it; Avonic doesn't copy that
    /// (<c>docs/infra/ionic-issues.md</c>, #38).
    /// </summary>
    private AvonicOverlay? BackTarget => GetPresentedOverlay(o => o is not AvonicToast);

    /// <summary>
    /// <see cref="BackTarget"/> for <paramref name="topLevel"/>, without making it a host: what defers to an overlay on back, as
    /// <c>ion-menu</c>'s back does, takes the same one as the overlays' own back.
    /// </summary>
    internal static AvonicOverlay? BackTargetIn(TopLevel topLevel) =>
        s_hosts.TryGetValue(topLevel, out var host) && host._layer == OverlayLayer.GetOverlayLayer(topLevel)
            ? host.BackTarget
            : null;

    /// <summary>
    /// Ionic's <c>keydown</c> listener on the document: Escape dismisses the top overlay with the backdrop role, if it allows it.
    /// Nothing is prevented. A key a control has handled, as a <c>ComboBox</c> handles Escape to close its drop-down, doesn't
    /// come, as a stopped <c>keydown</c> never reaches the document.
    /// </summary>
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && IsInTree && BackTarget is { BackdropDismissEnabled: true } top)
        {
            top.DismissFromInput(OverlayRoles.Backdrop);
        }
    }

    /// <summary>
    /// Ionic's <c>ionBackButton</c> listener: the top overlay, if its backdrop can dismiss it, registers at priority 100 to dismiss
    /// it, the same as Escape. Its dismissal isn't waited for, as Ionic's handler doesn't return it, so that a back press can still
    /// reach an alert a modal's <c>canDismiss</c> shows.
    /// </summary>
    private void OnIonBackButton(object? sender, BackButtonEventArgs e)
    {
        if (IsInTree && BackTarget is { BackdropDismissEnabled: true } top)
        {
            e.Register(HardwareBackButton.OverlayBackButtonPriority, _ => top.DismissFromInput(OverlayRoles.Backdrop));
        }
    }

    /// <summary>
    /// With no <see cref="AvonicApp"/> to raise <see cref="HardwareBackButton.IonBackButtonEvent"/>, the same straight from the
    /// back request, so that an overlay dismisses on back without one: handled when it dismisses, as Ionic's registered handler
    /// stops the app's own back. An app's handler that has already handled it keeps it. Nothing with
    /// <see cref="AvonicConfig.HardwareBackButton"/> off.
    /// </summary>
    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (HardwareBackButton.IsStarted(_topLevel) || !AvonicConfig.HardwareBackButton || !IsInTree)
        {
            return;
        }

        if (BackTarget is { BackdropDismissEnabled: true } top)
        {
            e.Handled = true;
            top.DismissFromInput(OverlayRoles.Backdrop);
        }
    }

    // ── The focus trap: Ionic's trapKeyboardFocus ─────────────────────────────────────────────

    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (!IsInTree || e.Source is not IInputElement target || GetPresentedOverlay(o => o.StealsFocus) is not { } last || !last.FocusTrapEnabled)
        {
            return;
        }

        var method = e.NavigationMethod;
        if (last.FocusTrapWrapper is { } wrapper)
        {
            TrapScopedFocus(last, wrapper, target, method);
        }
        else
        {
            TrapShadowFocus(last, target, method);
        }
    }

    private void TrapScopedFocus(AvonicOverlay last, Control wrapper, IInputElement target, NavigationMethod method)
    {
        if (ReferenceEquals(target, last))
        {
            last.LastFocus = null;
        }
        else if (IsInToast(target))
        {
            FocusElementInContext(last.LastFocus, last, method);
        }
        else
        {
            if (!Contains(last, target))
            {
                return;
            }

            if (Contains(wrapper, target) || ReferenceEquals(target, last.GetVisualDescendants().OfType<AvonicBackdrop>().FirstOrDefault()))
            {
                last.LastFocus = target;
            }
            else
            {
                // A sentinel: wrap to the first, or to the last if the first is where focus came from (Shift+Tab).
                var lastFocus = last.LastFocus;
                FocusFirstDescendant(wrapper, last, method);
                if (ReferenceEquals(lastFocus, Focused))
                {
                    FocusLastDescendant(wrapper, last, method);
                }

                last.LastFocus = Focused;
            }
        }
    }

    private void TrapShadowFocus(AvonicOverlay last, IInputElement target, NavigationMethod method)
    {
        if (Contains(last, target))
        {
            last.LastFocus = target;
        }
        else if (IsInToast(target))
        {
            FocusElementInContext(last.LastFocus, last, method);
        }
        else
        {
            var lastFocus = last.LastFocus;
            FocusFirstDescendant(last, last, method);
            if (ReferenceEquals(lastFocus, Focused))
            {
                FocusLastDescendant(last, last, method);
            }

            last.LastFocus = Focused;
        }
    }

    private IInputElement? Focused => AvonicOverlay.Focused(_topLevel);

    /// <summary>Ionic's <c>target.tagName === 'ION-TOAST'</c>: a toast's own content is retargeted to it by its shadow root.</summary>
    private static bool IsInToast(IInputElement target) =>
        target is Visual visual && visual.GetSelfAndVisualAncestors().OfType<AvonicOverlay>().FirstOrDefault() is { StealsFocus: false };

    /// <summary>
    /// Ionic's <c>contains</c>, which includes the element itself. A popup opened from inside, such as a <c>ComboBox</c>'s
    /// drop-down, is inside too: it's in another layer or window, but its logical parent is in the container. In Ionic the
    /// drop-down of an <c>ion-select</c> is an overlay of its own, on top.
    /// </summary>
    internal static bool Contains(Visual container, IInputElement target) =>
        target is Visual visual && (visual == container || container.IsVisualAncestorOf(visual) || container.IsLogicalAncestorOf(visual));

    /// <summary>
    /// Ionic's <c>focusableQueryString</c> in Avalonia's words: what Tab would stop at, in visual-tree order. Not an
    /// <see cref="AvonicContent"/>'s scroller, which Tab stops at as Chromium's does, but which the query, of elements and
    /// <c>tabindex</c>, never finds in its shadow root.
    /// </summary>
    internal static IEnumerable<InputElement> Focusables(Visual container) =>
        container.GetVisualDescendants().OfType<InputElement>()
            .Where(e => e.Focusable && e.IsEffectivelyEnabled && e.IsEffectivelyVisible && KeyboardNavigation.GetIsTabStop(e)
                && e is not ScrollViewer { TemplatedParent: AvonicContent });

    internal static void FocusFirstDescendant(Visual container, InputElement fallback, NavigationMethod method) =>
        FocusElementInContext(Focusables(container).FirstOrDefault(), fallback, method);

    internal static void FocusLastDescendant(Visual container, InputElement fallback, NavigationMethod method) =>
        FocusElementInContext(Focusables(container).LastOrDefault(), fallback, method);

    /// <summary>Ionic <c>focusElementInContext</c>, and <c>focusElementInOverlay</c>, which is the same: the element, with its navigation method so a Tab wrap shows the ring, else the fallback.</summary>
    private static void FocusElementInContext(IInputElement? element, InputElement fallback, NavigationMethod method)
    {
        if (element is not null)
        {
            element.Focus(method);
        }
        else
        {
            fallback.Focus();
        }
    }
}
