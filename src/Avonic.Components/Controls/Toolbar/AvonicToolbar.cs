using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-toolbar</c>: a row of slots, usually in an <see cref="AvonicHeader"/> or <see cref="AvonicFooter"/>. The look,
/// and md's order of the slots, are in the theme. See <c>docs/components/ion-toolbar/README.md</c>.
/// </summary>
[TemplatePart("PART_Background", typeof(Border))]
[TemplatePart("PART_Container", typeof(Border))]
[TemplatePart("PART_Content", typeof(Border))]
[TemplatePart("PART_Start", typeof(ContentPresenter))]
[TemplatePart("PART_Secondary", typeof(ContentPresenter))]
[TemplatePart("PART_ContentPresenter", typeof(ContentPresenter))]
[TemplatePart("PART_Primary", typeof(ContentPresenter))]
[TemplatePart("PART_End", typeof(ContentPresenter))]
[PseudoClasses(":toolbar-title-default", ":toolbar-title-small", ":toolbar-title-large")]
public class AvonicToolbar : TemplatedControl, IIonStyleHost
{
    /// <summary>What <see cref="OnIonStyle"/> has been told, per type of child.</summary>
    private readonly IonStyleClasses _childStyles = new(":toolbar-");

    /// <summary>Ionic <c>color</c>.</summary>
    public static readonly StyledProperty<string?> ColorProperty =
        ColorPalette.ColorProperty.AddOwner<AvonicToolbar>();

    /// <summary>Ionic's default slot, between the named ones.</summary>
    public static readonly StyledProperty<object?> ContentProperty =
        AvaloniaProperty.Register<AvonicToolbar, object?>(nameof(Content));

    /// <summary>Defines the <see cref="ContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> ContentTemplateProperty =
        AvaloniaProperty.Register<AvonicToolbar, IDataTemplate?>(nameof(ContentTemplate));

    /// <summary>Ionic's <c>start</c> slot: the left in LTR, the right in RTL.</summary>
    public static readonly StyledProperty<object?> StartContentProperty =
        AvaloniaProperty.Register<AvonicToolbar, object?>(nameof(StartContent));

    /// <summary>Defines the <see cref="StartContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> StartContentTemplateProperty =
        AvaloniaProperty.Register<AvonicToolbar, IDataTemplate?>(nameof(StartContentTemplate));

    /// <summary>Ionic's <c>secondary</c> slot: straight after the default slot in md.</summary>
    public static readonly StyledProperty<object?> SecondaryContentProperty =
        AvaloniaProperty.Register<AvonicToolbar, object?>(nameof(SecondaryContent));

    /// <summary>Defines the <see cref="SecondaryContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> SecondaryContentTemplateProperty =
        AvaloniaProperty.Register<AvonicToolbar, IDataTemplate?>(nameof(SecondaryContentTemplate));

    /// <summary>Ionic's <c>primary</c> slot: after the secondary slot in md.</summary>
    public static readonly StyledProperty<object?> PrimaryContentProperty =
        AvaloniaProperty.Register<AvonicToolbar, object?>(nameof(PrimaryContent));

    /// <summary>Defines the <see cref="PrimaryContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> PrimaryContentTemplateProperty =
        AvaloniaProperty.Register<AvonicToolbar, IDataTemplate?>(nameof(PrimaryContentTemplate));

    /// <summary>Ionic's <c>end</c> slot: the right in LTR, the left in RTL.</summary>
    public static readonly StyledProperty<object?> EndContentProperty =
        AvaloniaProperty.Register<AvonicToolbar, object?>(nameof(EndContent));

    /// <summary>Defines the <see cref="EndContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> EndContentTemplateProperty =
        AvaloniaProperty.Register<AvonicToolbar, IDataTemplate?>(nameof(EndContentTemplate));

    private AvonicButtons? _first;
    private AvonicButtons? _last;

    // start, secondary, primary, end: what each slot presents, which is the content or what a template made of it.
    private ContentPresenter?[] _slots = [];

    /// <summary>
    /// The color to use from your application's color palette. Default options are: <c>"primary"</c>, <c>"secondary"</c>,
    /// <c>"tertiary"</c>, <c>"success"</c>, <c>"warning"</c>, <c>"danger"</c>, <c>"light"</c>, <c>"medium"</c>, and
    /// <c>"dark"</c>. For more information on colors, see
    /// <see href="https://ionicframework.com/docs/theming/basics">theming</see>.
    /// </summary>
    public string? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Content is placed between the named slots if provided without a slot.</summary>
    [Avalonia.Metadata.Content]
    public object? Content
    {
        get => GetValue(ContentProperty);
        set => SetValue(ContentProperty, value);
    }

    /// <summary>The template for <see cref="Content"/>.</summary>
    public IDataTemplate? ContentTemplate
    {
        get => GetValue(ContentTemplateProperty);
        set => SetValue(ContentTemplateProperty, value);
    }

    /// <summary>Content is placed to the left of the toolbar text in LTR, and to the right in RTL.</summary>
    public object? StartContent
    {
        get => GetValue(StartContentProperty);
        set => SetValue(StartContentProperty, value);
    }

    /// <summary>The template for <see cref="StartContent"/>.</summary>
    public IDataTemplate? StartContentTemplate
    {
        get => GetValue(StartContentTemplateProperty);
        set => SetValue(StartContentTemplateProperty, value);
    }

    /// <summary>
    /// Content is placed directly to the right of the toolbar text in LTR, and to the left in RTL, as in Ionic's <c>md</c> mode.
    /// </summary>
    public object? SecondaryContent
    {
        get => GetValue(SecondaryContentProperty);
        set => SetValue(SecondaryContentProperty, value);
    }

    /// <summary>The template for <see cref="SecondaryContent"/>.</summary>
    public IDataTemplate? SecondaryContentTemplate
    {
        get => GetValue(SecondaryContentTemplateProperty);
        set => SetValue(SecondaryContentTemplateProperty, value);
    }

    /// <summary>
    /// Content is placed to the far right of the toolbar text in LTR, and to the far left in RTL, as in Ionic's <c>md</c> mode:
    /// after <see cref="SecondaryContent"/>, before <see cref="EndContent"/>.
    /// </summary>
    public object? PrimaryContent
    {
        get => GetValue(PrimaryContentProperty);
        set => SetValue(PrimaryContentProperty, value);
    }

    /// <summary>The template for <see cref="PrimaryContent"/>.</summary>
    public IDataTemplate? PrimaryContentTemplate
    {
        get => GetValue(PrimaryContentTemplateProperty);
        set => SetValue(PrimaryContentTemplateProperty, value);
    }

    /// <summary>Content is placed to the right of the toolbar text in LTR, and to the left in RTL.</summary>
    public object? EndContent
    {
        get => GetValue(EndContentProperty);
        set => SetValue(EndContentProperty, value);
    }

    /// <summary>The template for <see cref="EndContent"/>.</summary>
    public IDataTemplate? EndContentTemplate
    {
        get => GetValue(EndContentTemplateProperty);
        set => SetValue(EndContentTemplateProperty, value);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicToolbar"/> class.</summary>
    public AvonicToolbar()
    {
        AddHandler(IonStyle.IonStyleEvent, OnIonStyle);
    }

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        foreach (var slot in _slots.OfType<ContentPresenter>())
        {
            slot.PropertyChanged -= OnSlotPropertyChanged;
        }

        _slots =
        [
            e.NameScope.Find<ContentPresenter>("PART_Start"),
            e.NameScope.Find<ContentPresenter>("PART_Secondary"),
            e.NameScope.Find<ContentPresenter>("PART_Primary"),
            e.NameScope.Find<ContentPresenter>("PART_End"),
        ];

        foreach (var slot in _slots.OfType<ContentPresenter>())
        {
            slot.PropertyChanged += OnSlotPropertyChanged;
        }

        UpdateButtonsSlots();
    }

    // A slot's content changing changes what it presents, so this follows StartContent and the rest too.
    private void OnSlotPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ContentPresenter.ChildProperty)
        {
            UpdateButtonsSlots();
        }
    }

    /// <summary>
    /// <c>componentWillLoad</c>: <c>buttons-first-slot</c> on the first <c>ion-buttons</c> in the start slot, and
    /// <c>buttons-last-slot</c> on the last in the end slot, or else primary, or else secondary.
    /// </summary>
    private void UpdateButtonsSlots()
    {
        var first = InSlot(0, StartContent).FirstOrDefault();
        var last = InSlot(3, EndContent).LastOrDefault()
            ?? InSlot(2, PrimaryContent).LastOrDefault()
            ?? InSlot(1, SecondaryContent).LastOrDefault();

        if (!ReferenceEquals(first, _first))
        {
            _first?.SetSlotClass(":buttons-first-slot", false);
            _first = first;
        }

        if (!ReferenceEquals(last, _last))
        {
            _last?.SetSlotClass(":buttons-last-slot", false);
            _last = last;
        }

        _first?.SetSlotClass(":buttons-first-slot", true);
        _last?.SetSlotClass(":buttons-last-slot", true);
    }

    /// <summary>
    /// <c>childrenStyle</c>: it stops the event, and each true key becomes <c>:toolbar-key</c>, kept per type of child, as Ionic's
    /// by tag name. A title gives <c>:toolbar-title-default</c>, <c>-small</c> or <c>-large</c>. md has no rules on them.
    /// </summary>
    private void OnIonStyle(object? sender, IonStyleEventArgs e) => _childStyles.Apply(PseudoClasses, e);

    void IIonStyleHost.Hear(IonStyleEventArgs e) => OnIonStyle(this, e);

    /// <summary>
    /// What has <c>slot="…"</c>: what the slot presents, or what a panel there holds, as a panel stands for the slot. Before the
    /// template is applied, the slot's content.
    /// </summary>
    private IEnumerable<AvonicButtons> InSlot(int slot, object? content) =>
        InSlot(slot < _slots.Length && _slots[slot] is { } presenter ? presenter.Child : content);

    private static IEnumerable<AvonicButtons> InSlot(object? content) => content switch
    {
        AvonicButtons buttons => [buttons],
        Panel panel => panel.Children.OfType<AvonicButtons>(),
        _ => [],
    };
}
