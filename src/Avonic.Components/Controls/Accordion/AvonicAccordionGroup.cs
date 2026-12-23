using System.Collections;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-accordion-group</c>: holds which of its <see cref="AvonicAccordion"/>s are open, as <see cref="Value"/>, and
/// decides what a tap on one does. It's an <see cref="ItemsControl"/>, as <c>ion-list</c> is, and an accordion is its own
/// container.
/// </summary>
[PseudoClasses(":expand-compact", ":expand-inset")]
public class AvonicAccordionGroup : ItemsControl
{
    /// <summary>Ionic <c>animated</c>: whether its accordions animate as they open and close.</summary>
    public static readonly StyledProperty<bool> AnimatedProperty =
        AvaloniaProperty.Register<AvonicAccordionGroup, bool>(nameof(Animated), true);

    /// <summary>Ionic <c>multiple</c>: more than one accordion can be open.</summary>
    public static readonly StyledProperty<bool> MultipleProperty =
        AvaloniaProperty.Register<AvonicAccordionGroup, bool>(nameof(Multiple));

    /// <summary>Ionic <c>readonly</c>: its accordions can't be toggled, and don't look any different.</summary>
    public static readonly StyledProperty<bool> ReadonlyProperty =
        AvaloniaProperty.Register<AvonicAccordionGroup, bool>(nameof(Readonly));

    /// <summary>Ionic <c>expand</c>.</summary>
    public static readonly StyledProperty<AccordionGroupExpand> ExpandProperty =
        AvaloniaProperty.Register<AvonicAccordionGroup, AccordionGroupExpand>(nameof(Expand));

    /// <summary>
    /// Ionic <c>value</c>: the <see cref="AvonicAccordion.Value"/> of the open accordion, a list of them with
    /// <see cref="Multiple"/>, or null for none. A <see cref="string"/>, or an <see cref="IEnumerable{T}"/> of them. Two-way by
    /// default, as a tap changes it.
    /// </summary>
    public static readonly StyledProperty<object?> ValueProperty =
        AvaloniaProperty.Register<AvonicAccordionGroup, object?>(nameof(Value), defaultBindingMode: BindingMode.TwoWay);

    /// <summary>Ionic <c>ionChange</c>: a tap or a key changed <see cref="Value"/>. Setting it doesn't raise this.</summary>
    public static readonly RoutedEvent<AccordionGroupChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicAccordionGroup, AccordionGroupChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    private readonly ListLike _values = new();
    private bool _didLoad;
    private bool _notifyPosted;

    /// <summary>A <see cref="Avalonia.Controls.Primitives.TemplatedControl"/> clips by default, and the group doesn't, so an inset accordion's shadow shows.</summary>
    static AvonicAccordionGroup()
    {
        ClipToBoundsProperty.OverrideDefaultValue<AvonicAccordionGroup>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicAccordionGroup"/> class.</summary>
    public AvonicAccordionGroup()
    {
        UpdateExpand();
    }

    /// <summary>
    /// If <see langword="true"/>, all accordions inside of the accordion group will animate when expanding or collapsing.
    /// </summary>
    public bool Animated
    {
        get => GetValue(AnimatedProperty);
        set => SetValue(AnimatedProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, the accordion group can have multiple accordion components expanded at the same time.
    /// </summary>
    public bool Multiple
    {
        get => GetValue(MultipleProperty);
        set => SetValue(MultipleProperty, value);
    }

    /// <summary>
    /// If <see langword="true"/>, the accordion group cannot be interacted with, but does not alter the opacity.
    /// </summary>
    public bool Readonly
    {
        get => GetValue(ReadonlyProperty);
        set => SetValue(ReadonlyProperty, value);
    }

    /// <summary>
    /// Describes the expansion behavior for each accordion. Possible values are <see cref="AccordionGroupExpand.Compact"/> and
    /// <see cref="AccordionGroupExpand.Inset"/>. Defaults to <see cref="AccordionGroupExpand.Compact"/>.
    /// </summary>
    public AccordionGroupExpand Expand
    {
        get => GetValue(ExpandProperty);
        set => SetValue(ExpandProperty, value);
    }

    /// <summary>
    /// The value of the accordion group. This controls which accordions are expanded. This should be an array of strings only
    /// when <see cref="Multiple"/> is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// A <see cref="string"/>, or an <see cref="IEnumerable{T}"/> of them; null for none.
    /// </remarks>
    public object? Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// <para>
    /// Emitted when the value property has changed as a result of a user action such as a click.
    /// </para>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<AccordionGroupChangeEventArgs>? IonChange
    {
        add => AddHandler(IonChangeEvent, value);
        remove => RemoveHandler(IonChangeEvent, value);
    }

    /// <summary>Ionic's internal <c>ionValueChange</c>, which each accordion inside listens to.</summary>
    internal event Action? ValueChange;

    /// <summary>Whether an accordion with this value is open. <c>Array.isArray(value) ? value.includes(v) : value === v</c>.</summary>
    internal static bool Includes(object? value, string? accordionValue) => AsList(value).Contains(accordionValue!) && accordionValue is not null;

    /// <summary>What it holds at each index: the accordion, whether it's an item or made from the template, or null.</summary>
    internal IList Elements()
    {
        var elements = new List<AvonicAccordion?>(ItemCount);
        for (var i = 0; i < ItemCount; i++)
        {
            elements.Add(ContainerFromIndex(i) switch
            {
                AvonicAccordion accordion => accordion,
                ContentPresenter { Child: AvonicAccordion accordion } => accordion,
                null => Items[i] as AvonicAccordion,
                _ => null,
            });
        }

        return elements;
    }

    /// <summary><c>getAccordions</c>: its own accordions, not those further in.</summary>
    internal IEnumerable<AvonicAccordion> Accordions() => Elements().OfType<AvonicAccordion>();

    /// <summary>The group an accordion is a child of: as an item, or made from the item template, in a presenter.</summary>
    internal static AvonicAccordionGroup? OwnerOf(AvonicAccordion accordion) => accordion.Parent switch
    {
        AvonicAccordionGroup group => group,
        ContentPresenter presenter when ItemsControlFromItemContainer(presenter) is AvonicAccordionGroup group => group,
        _ => null,
    };

    /// <inheritdoc/>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey) =>
        NeedsContainer<AvonicAccordion>(item, out recycleKey);

    /// <summary>Which accordion is first and last changes with the items, whether they're its own or from <c>ItemsSource</c>.</summary>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);
        PostNotify();
    }

    /// <inheritdoc/>
    protected override void ClearContainerForItemOverride(Control container)
    {
        base.ClearContainerForItemOverride(container);
        PostNotify();
    }

    /// <inheritdoc/>
    protected override void ContainerIndexChangedOverride(Control container, int oldIndex, int newIndex)
    {
        base.ContainerIndexChangedOverride(container, oldIndex, newIndex);
        PostNotify();
    }

    /// <summary>Once the items have settled, and a template's accordion is in its presenter.</summary>
    private void PostNotify()
    {
        if (_notifyPosted)
        {
            return;
        }

        _notifyPosted = true;
        Dispatcher.UIThread.Post(() =>
        {
            _notifyPosted = false;
            NotifyAccordions();
        }, DispatcherPriority.Loaded);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ValueProperty)
        {
            _values.OnValueChanged(change.NewValue);
            OnValueChanged();
        }
        else if (change.Property == ExpandProperty)
        {
            UpdateExpand();
            NotifyAccordions();
        }
        else if (change.Property == ReadonlyProperty)
        {
            NotifyAccordions();
        }
    }

    /// <summary>
    /// <c>componentDidLoad</c> calls the watcher by hand, once, so the accordions hear of the value it started with. An accordion
    /// only counts a tap, or a later change, as an interaction.
    /// </summary>
    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (!_didLoad)
        {
            _didLoad = true;
            OnValueChanged();
        }
    }

    private void UpdateExpand()
    {
        PseudoClasses.Set(":expand-compact", Expand == AccordionGroupExpand.Compact);
        PseudoClasses.Set(":expand-inset", Expand == AccordionGroupExpand.Inset);
    }

    private void NotifyAccordions()
    {
        foreach (var accordion in Accordions())
        {
            accordion.OnGroupChanged();
        }
    }

    /// <summary><c>valueChanged</c>.</summary>
    private void OnValueChanged()
    {
        if (!Multiple && Value is IEnumerable and not string)
        {
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(
                this,
                "[ion-accordion-group] - An array of values was passed, but multiple is \"false\". This is incorrect usage and may result in unexpected behaviors. To dismiss this warning, pass a string to the \"value\" property when multiple=\"false\".");
        }

        ValueChange?.Invoke();
    }

    /// <summary>
    /// <c>setValue</c>: only for a user's action. <see cref="AvaloniaObject.SetCurrentValue"/>, so a binding stays. A handler's
    /// exception is logged, as <c>emit()</c> reports it, and the tap goes on: the accordion's render, and the click around (#360).
    /// A list is written in the type the app gave, for a view model's typed property (#380); the event has a <c>string[]</c>.
    /// </summary>
    private void SetValueFromUser(object? value)
    {
        SetCurrentValue(ValueProperty, value is string[] values ? _values.From(values) : value);
        ReportException.Raise(this, new AccordionGroupChangeEventArgs(IonChangeEvent, value));
    }

    /// <summary>The value as a list of strings, which both a tap and <see cref="Includes"/> read, so that they agree.</summary>
    private static List<string> AsList(object? value) => value switch
    {
        null => [],
        string single => [single],
        IEnumerable many => many.Cast<object?>().Select(v => v as string ?? v?.ToString() ?? string.Empty).ToList(),
        _ => [value.ToString() ?? string.Empty],
    };

    /// <summary><c>requestAccordionToggle</c>.</summary>
    internal void RequestAccordionToggle(string? accordionValue, bool expand)
    {
        // Ionic checks disabled here too. An accordion in a disabled group is disabled itself, through IsEnabled, so it never asks.
        if (Readonly)
        {
            return;
        }

        if (expand)
        {
            if (Multiple)
            {
                var values = AsList(Value);
                if (!values.Contains(accordionValue!) && accordionValue is not null)
                {
                    SetValueFromUser(values.Append(accordionValue).ToArray());
                }
            }
            else
            {
                SetValueFromUser(accordionValue);
            }
        }
        else if (Multiple)
        {
            SetValueFromUser(AsList(Value).Where(v => v != accordionValue).ToArray());
        }
        else
        {
            SetValueFromUser(null);
        }
    }

    // ── Keys ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>onKeydown</c>, in place of an <see cref="ItemsControl"/>'s own arrow keys. Only with focus in an accordion's header, so
    /// that a control in the content keeps its keys. Ionic doesn't prevent the key's default, so it isn't handled: a scroller
    /// around still scrolls, as a page does.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key is not (Key.Down or Key.Up or Key.Home or Key.End) || e.Source is not Visual source)
        {
            return;
        }

        var inHeader = false;
        AvonicAccordion? accordionEl = null;
        foreach (var accordion in source.GetSelfAndVisualAncestors().OfType<AvonicAccordion>())
        {
            accordionEl ??= accordion;
            if (accordion.IsInHeader(source))
            {
                inHeader = true;
                break;
            }
        }

        if (!inHeader || accordionEl is null)
        {
            return;
        }

        // closest('ion-accordion-group') === this, and in its own accordions: the second means the first, here.
        var accordions = Accordions().ToList();
        var start = accordions.IndexOf(accordionEl);
        if (start == -1)
        {
            return;
        }

        // Where to look, in order: the next or the previous, wrapping, or the first or the last. An accordion that can't take focus,
        // as a disabled one can't here, is passed over, rather than stop the keys there.
        var count = accordions.Count;
        var order = e.Key switch
        {
            Key.Down => Enumerable.Range(1, count).Select(i => (start + i) % count),
            Key.Up => Enumerable.Range(1, count).Select(i => (start - i + count) % count),
            Key.Home => Enumerable.Range(0, count),
            _ => Enumerable.Range(0, count).Select(i => count - 1 - i),
        };

        foreach (var index in order)
        {
            // focus() on a host with delegatesFocus that already holds focus leaves it where it is.
            if (accordions[index].IsKeyboardFocusWithin || accordions[index].FocusFirst())
            {
                return;
            }
        }
    }

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <summary><c>role="presentation"</c>: it says nothing of itself, and its accordions are read as they are.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new NoneAutomationPeer(this);
}
