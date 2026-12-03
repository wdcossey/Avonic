using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Data;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-header</c>: the toolbars at the top of a page, with md's shadow below them, which <c>Classes="ion-no-border"</c>
/// removes. The first toolbar's top padding is <c>Avonic.SafeAreaTop</c>. It holds many children and Ionic lists no slot, so
/// it's an <see cref="ItemsControl"/>. See <c>docs/components/ion-toolbar/README.md</c>.
/// </summary>
[PseudoClasses(":collapse-none", ":collapse-condense", ":collapse-fade")]
public class AvonicHeader : ItemsControl
{
    /// <summary>
    /// Ionic <c>collapse</c>. <see cref="HeaderCollapse.Condense"/> is the header an ios page puts in its content for the
    /// collapsible large title, which md hides. <see cref="HeaderCollapse.Fade"/> only does something in ios.
    /// </summary>
    public static readonly StyledProperty<HeaderCollapse?> CollapseProperty =
        AvaloniaProperty.Register<AvonicHeader, HeaderCollapse?>(nameof(Collapse));

    private readonly StyleValue<AutomationLandmarkType?> _noRole = new();

    static AvonicHeader()
    {
        // role="banner"
        AutomationProperties.LandmarkTypeProperty.OverrideDefaultValue<AvonicHeader>(AutomationLandmarkType.Banner);

        // A TemplatedControl clips by default, which would cut off the shadow.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicHeader>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicHeader"/> class.</summary>
    public AvonicHeader()
    {
        PseudoClasses.Set(":collapse-none", true);

        // Bound once, before any style, so that an app's style still wins when collapse turns to condense after it.
        Bind(AutomationProperties.LandmarkTypeProperty, _noRole, BindingPriority.Style);
    }

    /// <summary>
    /// <para>
    /// Describes the scroll effect that will be applied to the header. Only applies in iOS mode.
    /// </para>
    /// <para>
    /// Typically used for <see href="https://ionicframework.com/docs/api/title#collapsible-large-titles">Collapsible Large
    /// Titles</see>.
    /// </para>
    /// </summary>
    /// <remarks>
    /// <see cref="HeaderCollapse.Condense"/> is the header an ios page puts in its content for the collapsible large title,
    /// which md hides. <see cref="HeaderCollapse.Fade"/> only does something in ios.
    /// </remarks>
    public HeaderCollapse? Collapse
    {
        get => GetValue(CollapseProperty);
        set => SetValue(CollapseProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == CollapseProperty)
        {
            var condense = Collapse == HeaderCollapse.Condense;
            PseudoClasses.Set(":collapse-condense", condense);

            // header-collapse-none and header-collapse-fade. md has no rules for them, but they're the host classes an app can
            // style, as in Ionic.
            PseudoClasses.Set(":collapse-none", Collapse is null);
            PseudoClasses.Set(":collapse-fade", Collapse == HeaderCollapse.Fade);

            // getRoleType: role="none" for a condensed header in md, as its large title is never shown. At style priority,
            // so an app's value wins.
            _noRole.SetWhen(condense, null);
        }
    }
}
