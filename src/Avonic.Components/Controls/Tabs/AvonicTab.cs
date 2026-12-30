using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.LogicalTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-tab</c>: one page of an <see cref="AvonicTabs"/>, hidden until it's selected. A hidden tab keeps its content. See
/// <c>docs/components/ion-tabs/README.md</c>.
/// </summary>
public class AvonicTab : ContentControl
{
    /// <summary>
    /// Ionic <c>tab</c>: the id that <see cref="AvonicTabs.Select(string)"/>, an <see cref="AvonicTabButton"/> and a bar's
    /// <see cref="AvonicTabBar.SelectedTab"/> name it by.
    /// </summary>
    public static readonly StyledProperty<string?> TabProperty =
        AvaloniaProperty.Register<AvonicTab, string?>(nameof(Tab));

    /// <summary>
    /// Ionic <c>component</c>: what the tab shows, built the first time it's shown, which is Ionic's lazy loading, and kept. The forms
    /// an <see cref="AvonicNav"/>'s page has: a <see cref="Control"/>, a <see cref="System.Type"/> of one, a
    /// <see cref="Func{TResult}"/> of one, or a view model.
    /// </summary>
    public static readonly StyledProperty<object?> ComponentProperty =
        AvaloniaProperty.Register<AvonicTab, object?>(nameof(Component));

    /// <summary>Ionic's internal <c>active</c>: shown.</summary>
    public static readonly DirectProperty<AvonicTab, bool> IsActiveProperty =
        AvaloniaProperty.RegisterDirect<AvonicTab, bool>(nameof(IsActive), tab => tab.IsActive);

    private bool _isActive;
    private bool _checkedComponent;
    private bool _loaded;
    private bool _waitsForTree;
    private readonly StyleValue<bool> _hidden = new();

    static AvonicTab()
    {
        ComponentProperty.Changed.AddClassHandler<AvonicTab>((tab, _) =>
        {
            tab.UpdatePageClass();

            // The first tab is selected before it joins the logical tree, where its bindings get their DataContext, so its component
            // can come once it's active.
            tab.PrepareIfActive();
        });

        // .ion-page has no overflow rule (measured: visible), so a fullscreen AvonicContent in a tab reaches behind the tab bar,
        // which is drawn over it. A TemplatedControl clips by default.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicTab>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicTab"/> class.</summary>
    public AvonicTab()
    {
        // !important: above an app's plain style, whenever the tab is hidden, as a trigger's priority is above a plain style's.
        // An app's own IsVisible still wins, as everywhere here, and so does its style with a class or a pseudoclass, which comes
        // after this. Bound once, so that the answer doesn't depend on when the tab was hidden.
        Bind(IsVisibleProperty, _hidden, BindingPriority.StyleTrigger);
        UpdateHidden();
        UpdatePageClass();
    }

    /// <summary>
    /// A tab id must be provided for each <see cref="AvonicTab"/>. It's used internally to reference the selected tab or by the
    /// router to switch between them.
    /// </summary>
    /// <remarks>
    /// Avonic has no router: <see cref="AvonicTabs.Select(string)"/>, an <see cref="AvonicTabButton"/> and a bar's
    /// <see cref="AvonicTabBar.SelectedTab"/> name the tab by it.
    /// </remarks>
    public string? Tab
    {
        get => GetValue(TabProperty);
        set => SetValue(TabProperty, value);
    }

    /// <summary>The component to display inside of the tab.</summary>
    /// <remarks>
    /// A <see cref="Control"/>; a <see cref="System.Type"/> of one with a parameterless constructor; a <see cref="Func{TResult}"/> of
    /// <see cref="Control"/>; or anything else, a view model, which the data template found from the tab builds, with the object as
    /// the page's <see cref="StyledElement.DataContext"/>. It's built the first time the tab is shown, which is Ionic's lazy loading,
    /// or when it comes, if the tab is already shown, as a binding's can. It's built once: a later value changes nothing.
    /// </remarks>
    public object? Component
    {
        get => GetValue(ComponentProperty);
        set => SetValue(ComponentProperty, value);
    }

    /// <summary>Whether the tab is the one shown: Ionic's internal <c>active</c>, which <see cref="AvonicTabs"/> sets.</summary>
    public bool IsActive
    {
        get => _isActive;
        internal set => SetIsActive(value, prepare: true);
    }

    private void SetIsActive(bool value, bool prepare)
    {
        if (SetAndRaise(IsActiveProperty, ref _isActive, value))
        {
            // changeActive: the component is built when the tab becomes active.
            if (value && prepare)
            {
                PrepareLazyLoaded();
            }

            UpdateHidden();
        }
    }

    /// <summary>Ionic <c>setActive()</c>: builds the component and shows the tab. It hides no other tab, as Ionic's doesn't.</summary>
    public void SetActive()
    {
        // Built before IsActive is heard of; and one that failed isn't tried twice in one call.
        PrepareLazyLoaded();
        SetIsActive(true, prepare: false);
    }

    /// <inheritdoc/>
    protected override void OnAttachedToLogicalTree(LogicalTreeAttachmentEventArgs e)
    {
        base.OnAttachedToLogicalTree(e);

        CheckComponent();

        // componentWillLoad: an active tab's component is built, if it waited for this. One that failed waits for the next activation.
        if (_waitsForTree)
        {
            PrepareIfActive();
        }
    }

    private void PrepareIfActive()
    {
        if (_isActive)
        {
            PrepareLazyLoaded();
        }
    }

    /// <summary>
    /// <c>componentWillLoad</c>, in a dev build: a component and inline content can't be used together. Before the component is
    /// first built too, which can come before the tab joins the tree.
    /// </summary>
    private void CheckComponent()
    {
        if (_checkedComponent)
        {
            return;
        }

        _checkedComponent = true;
        if (Component is not null && Content is not null)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(
                this,
                "[ion-tab] - You can not use a lazy-loaded component in a tab and inlined content at the same time. " +
                "- Remove the component attribute in: <ion-tab component=\"{Component}\"> or " +
                "- Remove the embedded content inside the ion-tab: <ion-tab></ion-tab>",
                Component);
        }
    }

    /// <summary>
    /// <c>prepareLazyLoaded</c>: the component is built once, and given class <c>ion-page</c>, as <c>attachComponent</c> gives it; one
    /// that failed is tried again the next time. A tab with content keeps it, as a <see cref="ContentControl"/> holds one, and the
    /// component isn't built, as it would never show. A view model waits for the tree, where its data template is.
    /// </summary>
    private void PrepareLazyLoaded()
    {
        CheckComponent();
        _waitsForTree = false;
        if (_loaded || Component is not { } component || Content is not null)
        {
            return;
        }

        if (ComponentBuilder.NeedsTemplate(component) && !((ILogical)this).IsAttachedToLogicalTree)
        {
            _waitsForTree = true;
            return;
        }

        // loadPromise, set first: a component whose construction selects its own tab is built once too.
        _loaded = true;
        try
        {
            var page = ComponentBuilder.Build(this, component);
            page.Classes.Add("ion-page");
            SetCurrentValue(ContentProperty, page);
        }
        catch (Exception exception)
        {
            _loaded = false;
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, "[ion-tab] - Exception in prepareLazyLoaded: {Exception}", exception);
        }
    }

    /// <summary>
    /// <c>:host(.tab-hidden) { display: none !important }</c>, at a style trigger's priority, so that it survives a replaced theme
    /// and beats an app's plain style. Hidden, it's also out of the automation tree, as <c>aria-hidden</c> takes it out.
    /// </summary>
    private void UpdateHidden() => _hidden.SetWhen(!_isActive, false);

    /// <summary><c>'ion-page': component === undefined</c>, so that an <see cref="AvonicContent"/> in it takes it as its page.</summary>
    private void UpdatePageClass() => Classes.Set("ion-page", Component is null);

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new TabPeer(this);

    /// <summary>
    /// <c>role="tabpanel"</c>, <c>aria-labelledby="tab-button-{tab}"</c>: named by the tab button with the same id, in the same
    /// tabs.
    /// </summary>
    private sealed class TabPeer(AvonicTab owner) : ControlAutomationPeer(owner)
    {
        private AvonicTabButton? Button => owner.Tab is { } id
            ? owner.FindLogicalAncestorOfType<AvonicTabs>()?.TabButtons().FirstOrDefault(button => button.Tab == id)
            : null;

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Pane;

        /// <summary>An app's own name, then <c>aria-labelledby</c>, which beats the content's text, as it does in a browser.</summary>
        protected override string? GetNameCore() =>
            AutomationProperties.GetName(owner) is { Length: > 0 } own ? own
            : Button is { } button ? CreatePeerForElement(button).GetName()
            : base.GetNameCore();

        protected override AutomationPeer? GetLabeledByCore() =>
            base.GetLabeledByCore() ?? (Button is { } button ? CreatePeerForElement(button) : null);

        protected override bool IsContentElementCore() => true;

        protected override bool IsControlElementCore() => true;
    }
}
