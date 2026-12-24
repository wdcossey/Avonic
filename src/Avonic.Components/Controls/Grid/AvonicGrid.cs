using System.Collections.Specialized;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Input;
using Avalonia.Styling;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-grid</c>: a block of <see cref="AvonicRow"/>s, with padding, and a fixed width per breakpoint if
/// <see cref="Fixed"/>. Both come from the theme, from the viewport's breakpoint, which is the <see cref="TopLevel"/>'s width.
/// </summary>
[PseudoClasses(FixedPseudoClass, ":breakpoint-sm", ":breakpoint-md", ":breakpoint-lg", ":breakpoint-xl")]
public class AvonicGrid : ItemsControl
{
    /// <summary><c>grid-fixed</c>.</summary>
    public const string FixedPseudoClass = ":fixed";

    /// <summary>The style class whose <c>:host(.ion-no-padding)</c> rule takes the padding off the grid's columns.</summary>
    public const string NoPaddingClass = "ion-no-padding";

    /// <summary>Ionic <c>fixed</c>: a fixed width based on the screen size.</summary>
    public static readonly StyledProperty<bool> FixedProperty =
        AvaloniaProperty.Register<AvonicGrid, bool>(nameof(Fixed));

    /// <summary>The six <c>--ion-grid-column-padding*</c> variables, which <c>:host(.ion-no-padding)</c> sets to 0.</summary>
    private static readonly string[] ColumnPaddingKeys =
    [
        "Avonic.GridColumnPadding", "Avonic.GridColumnPaddingXs", "Avonic.GridColumnPaddingSm",
        "Avonic.GridColumnPaddingMd", "Avonic.GridColumnPaddingLg", "Avonic.GridColumnPaddingXl",
    ];

    /// <summary>
    /// What the grid's own CSS sets for what's inside it, in the grid's own <see cref="StyledElement.Styles"/>, as the card's: a
    /// lookup reads it after its <see cref="StyledElement.Resources"/>, so an app's own key there wins, as an app's style beats a
    /// <c>:host</c> rule, and an app can't replace it, as it can <c>Resources</c>.
    /// </summary>
    private readonly ResourceDictionary _hostRules = new();

    private GridViewport? _viewport;
    private ResourceDictionary? _noPadding;

    static AvonicGrid()
    {
        // overflow: visible. A TemplatedControl clips otherwise.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicGrid>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicGrid"/> class.</summary>
    public AvonicGrid()
    {
        Styles.Add(new Styles { Resources = _hostRules });
        Classes.CollectionChanged += OnClassesChanged;
    }

    /// <summary>If <see langword="true"/>, the grid will have a fixed width based on the screen size.</summary>
    public bool Fixed
    {
        get => GetValue(FixedProperty);
        set => SetValue(FixedProperty, value);
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == FixedProperty)
        {
            PseudoClasses.Set(FixedPseudoClass, Fixed);
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _viewport = GridViewport.Of(this);
        if (_viewport is not null)
        {
            _viewport.Changed += UpdateBreakpoint;
        }

        UpdateBreakpoint();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (_viewport is not null)
        {
            _viewport.Changed -= UpdateBreakpoint;
            _viewport = null;
        }
    }

    /// <summary>
    /// An <see cref="ItemsControl"/> moves focus with the arrow keys between controls directly in its <see cref="StackPanel"/>.
    /// A grid doesn't. Rows can't take focus, so it's only what an app puts in the grid without one.
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
    }

    /// <summary>No <c>role</c>: a <c>div</c>, not a list.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new NoneAutomationPeer(this);

    private void UpdateBreakpoint() => GridViewport.SetPseudoClasses(PseudoClasses, _viewport?.Breakpoint ?? 0);

    /// <summary>
    /// <c>:host(.ion-no-padding)</c> sets the column padding variables to 0, and they inherit to every column inside, a nested
    /// grid's too. Resources do the same here: see <see cref="_hostRules"/>. The grid's own padding is <c>padding.css</c>'s, in the
    /// theme.
    /// </summary>
    private void OnClassesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // Pseudoclasses are in the same collection, and change far more often.
        if (e.Action != NotifyCollectionChangedAction.Reset
            && e.NewItems?.Contains(NoPaddingClass) != true
            && e.OldItems?.Contains(NoPaddingClass) != true)
        {
            return;
        }

        UpdateNoPadding();
    }

    private void UpdateNoPadding()
    {
        if (Classes.Contains(NoPaddingClass))
        {
            if (_noPadding is null)
            {
                _noPadding = [];
                foreach (var key in ColumnPaddingKeys)
                {
                    _noPadding[key] = 0d;
                }

                // Merged in one go, so that the columns read their padding again once, not once for each key.
                _hostRules.MergedDictionaries.Add(_noPadding);
            }
        }
        else if (_noPadding is not null)
        {
            _hostRules.MergedDictionaries.Remove(_noPadding);
            _noPadding = null;
        }
    }
}
