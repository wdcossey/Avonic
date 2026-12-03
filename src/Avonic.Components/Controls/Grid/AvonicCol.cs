using System.Globalization;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Reactive;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-col</c>: a cell of an <see cref="AvonicRow"/>. Its size, offset, push and pull are numbers of columns out of
/// <c>Avonic.GridColumns</c> (12), each with a value per breakpoint, as <c>col.js</c> works them out. The row's
/// <see cref="RowPanel"/> lays it out. Its padding is in the theme.
/// </summary>
[PseudoClasses(":breakpoint-sm", ":breakpoint-md", ":breakpoint-lg", ":breakpoint-xl")]
public partial class AvonicCol : ContentControl
{
    /// <summary><c>var(--ion-grid-columns, 12)</c>: the fallback is in <c>col.js</c>, so it's here.</summary>
    public const double DefaultColumns = 12;

    /// <summary>The resource key for <c>--ion-grid-columns</c>.</summary>
    public const string ColumnsKey = "Avonic.GridColumns";

    /// <summary>Defines the <see cref="Size"/> property.</summary>
    public static readonly StyledProperty<string?> SizeProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(Size));
    /// <summary>Defines the <see cref="SizeXs"/> property.</summary>
    public static readonly StyledProperty<string?> SizeXsProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(SizeXs));
    /// <summary>Defines the <see cref="SizeSm"/> property.</summary>
    public static readonly StyledProperty<string?> SizeSmProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(SizeSm));
    /// <summary>Defines the <see cref="SizeMd"/> property.</summary>
    public static readonly StyledProperty<string?> SizeMdProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(SizeMd));
    /// <summary>Defines the <see cref="SizeLg"/> property.</summary>
    public static readonly StyledProperty<string?> SizeLgProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(SizeLg));
    /// <summary>Defines the <see cref="SizeXl"/> property.</summary>
    public static readonly StyledProperty<string?> SizeXlProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(SizeXl));

    /// <summary>Defines the <see cref="Offset"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(Offset));
    /// <summary>Defines the <see cref="OffsetXs"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetXsProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(OffsetXs));
    /// <summary>Defines the <see cref="OffsetSm"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetSmProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(OffsetSm));
    /// <summary>Defines the <see cref="OffsetMd"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetMdProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(OffsetMd));
    /// <summary>Defines the <see cref="OffsetLg"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetLgProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(OffsetLg));
    /// <summary>Defines the <see cref="OffsetXl"/> property.</summary>
    public static readonly StyledProperty<string?> OffsetXlProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(OffsetXl));

    /// <summary>Defines the <see cref="Push"/> property.</summary>
    public static readonly StyledProperty<string?> PushProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(Push));
    /// <summary>Defines the <see cref="PushXs"/> property.</summary>
    public static readonly StyledProperty<string?> PushXsProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PushXs));
    /// <summary>Defines the <see cref="PushSm"/> property.</summary>
    public static readonly StyledProperty<string?> PushSmProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PushSm));
    /// <summary>Defines the <see cref="PushMd"/> property.</summary>
    public static readonly StyledProperty<string?> PushMdProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PushMd));
    /// <summary>Defines the <see cref="PushLg"/> property.</summary>
    public static readonly StyledProperty<string?> PushLgProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PushLg));
    /// <summary>Defines the <see cref="PushXl"/> property.</summary>
    public static readonly StyledProperty<string?> PushXlProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PushXl));

    /// <summary>Defines the <see cref="Pull"/> property.</summary>
    public static readonly StyledProperty<string?> PullProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(Pull));
    /// <summary>Defines the <see cref="PullXs"/> property.</summary>
    public static readonly StyledProperty<string?> PullXsProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PullXs));
    /// <summary>Defines the <see cref="PullSm"/> property.</summary>
    public static readonly StyledProperty<string?> PullSmProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PullSm));
    /// <summary>Defines the <see cref="PullMd"/> property.</summary>
    public static readonly StyledProperty<string?> PullMdProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PullMd));
    /// <summary>Defines the <see cref="PullLg"/> property.</summary>
    public static readonly StyledProperty<string?> PullLgProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PullLg));
    /// <summary>Defines the <see cref="PullXl"/> property.</summary>
    public static readonly StyledProperty<string?> PullXlProperty = AvaloniaProperty.Register<AvonicCol, string?>(nameof(PullXl));

    // In BREAKPOINTS order: '', xs, sm, md, lg, xl.
    private static readonly StyledProperty<string?>[] SizeProperties =
        [SizeProperty, SizeXsProperty, SizeSmProperty, SizeMdProperty, SizeLgProperty, SizeXlProperty];

    private static readonly StyledProperty<string?>[] OffsetProperties =
        [OffsetProperty, OffsetXsProperty, OffsetSmProperty, OffsetMdProperty, OffsetLgProperty, OffsetXlProperty];

    private static readonly StyledProperty<string?>[] PushProperties =
        [PushProperty, PushXsProperty, PushSmProperty, PushMdProperty, PushLgProperty, PushXlProperty];

    private static readonly StyledProperty<string?>[] PullProperties =
        [PullProperty, PullXsProperty, PullSmProperty, PullMdProperty, PullLgProperty, PullXlProperty];

    private GridViewport? _viewport;
    private double _columns = DefaultColumns;

    static AvonicCol()
    {
        // overflow: visible. A ContentControl clips otherwise.
        ClipToBoundsProperty.OverrideDefaultValue<AvonicCol>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicCol"/> class.</summary>
    public AvonicCol()
    {
        // The column's own subscription, so it lives as long as the column, and follows it to any ancestor's resources.
        this.GetResourceObservable(ColumnsKey).Subscribe(new AnonymousObserver<object?>(OnColumnsChanged));
    }

    /// <summary>What <see cref="RowPanel"/> lays the column out as.</summary>
    internal ColumnKind Kind { get; private set; }

    /// <summary>A <see cref="ColumnKind.Fixed"/> column's width, as a fraction of the row.</summary>
    internal double Fraction { get; private set; }

    /// <summary><c>margin-inline-start</c>, as a fraction of the row.</summary>
    internal double OffsetFraction { get; private set; }

    /// <summary><c>left</c> or <c>right</c> on <c>position: relative</c>, as a fraction of the row, towards the end.</summary>
    internal double ShiftFraction { get; private set; }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property.OwnerType == typeof(AvonicCol) && change.Property is StyledProperty<string?>)
        {
            UpdateColumn();
        }
        else if (change.Property == IsVisibleProperty)
        {
            // In an ItemTemplate's container, the row skips a hidden column without measuring the container, which then
            // doesn't tell it when the column shows.
            this.FindAncestorOfType<RowPanel>()?.InvalidateMeasure();
        }
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _viewport = GridViewport.Of(this);
        if (_viewport is not null)
        {
            _viewport.Changed += UpdateColumn;
        }

        UpdateColumn();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (_viewport is not null)
        {
            _viewport.Changed -= UpdateColumn;
            _viewport = null;
        }
    }

    /// <summary><c>render()</c>: the inline style, from the props that match the viewport.</summary>
    private void UpdateColumn()
    {
        var breakpoint = _viewport?.Breakpoint ?? 0;
        GridViewport.SetPseudoClasses(PseudoClasses, breakpoint);

        var (kind, fraction) = CalculateSize(GetColumns(SizeProperties, breakpoint));
        var offset = Columns(GetColumns(OffsetProperties, breakpoint)) ?? 0;

        // Push sets left and pull right in LTR, and the other way round in RTL. With both, CSS ignores right in LTR and left
        // in RTL, so push wins either way. An invalid one is unset, which leaves the other.
        var shift = Columns(GetColumns(PushProperties, breakpoint)) ?? -Columns(GetColumns(PullProperties, breakpoint)) ?? 0;

        if (kind == Kind && fraction == Fraction && offset == OffsetFraction && shift == ShiftFraction)
        {
            return;
        }

        Kind = kind;
        Fraction = fraction;
        OffsetFraction = offset;
        ShiftFraction = shift;
        this.FindAncestorOfType<RowPanel>()?.InvalidateMeasure();
    }

    /// <summary>
    /// <c>getColumns</c>: the last breakpoint at or below the viewport with a value. The plain prop and <c>xs</c> always match,
    /// and <c>xs</c> comes later. An empty string is a value.
    /// </summary>
    private string? GetColumns(StyledProperty<string?>[] properties, int breakpoint)
    {
        string? matched = null;
        for (var i = 0; i < properties.Length; i++)
        {
            if (Math.Max(0, i - 1) <= breakpoint && GetValue(properties[i]) is { } columns)
            {
                matched = columns;
            }
        }

        return matched;
    }

    /// <summary>
    /// <c>calculateSize</c>. Nothing, or an empty string, keeps <c>col.css</c>. Anything else goes into
    /// <c>calc(n / var(--ion-grid-columns, 12) * 100%)</c>, where a value that isn't a number is invalid at computed-value
    /// time, which unsets <c>flex</c>, <c>width</c> and <c>max-width</c>.
    /// </summary>
    private (ColumnKind Kind, double Fraction) CalculateSize(string? columns)
    {
        if (string.IsNullOrEmpty(columns))
        {
            return (ColumnKind.Grow, 0);
        }

        if (columns == "auto")
        {
            return (ColumnKind.Auto, 0);
        }

        return Columns(columns) is { } fraction ? (ColumnKind.Fixed, fraction) : (ColumnKind.Content, 0);
    }

    /// <summary><c>calc(calc(n / var(--ion-grid-columns, 12)) * 100%)</c>, as a fraction, or null if it's no length.</summary>
    private double? Columns(string? columns) =>
        !string.IsNullOrEmpty(columns) && TryParseNumber(columns, out var n) ? n / _columns : null;

    /// <summary>A CSS <c>&lt;number&gt;</c>, with the spaces <c>calc()</c> allows around it.</summary>
    internal static bool TryParseNumber(string text, out double value)
    {
        value = 0;
        return CssNumber().IsMatch(text)
            && double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && double.IsFinite(value);
    }

    [GeneratedRegex(@"^\s*[+-]?(\d*\.\d+|\d+)([eE][+-]?\d+)?\s*$")]
    private static partial Regex CssNumber();

    /// <summary>A number of any type. Anything else, or a count that isn't positive, is unset, so 12.</summary>
    private void OnColumnsChanged(object? value)
    {
        var columns = value is IConvertible number && number.GetTypeCode() is >= TypeCode.SByte and <= TypeCode.Decimal
            ? number.ToDouble(CultureInfo.InvariantCulture)
            : DefaultColumns;

        _columns = columns > 0 && double.IsFinite(columns) ? columns : DefaultColumns;
        UpdateColumn();
    }

    /// <summary>
    /// The size of the column, in terms of how many columns it should take up out of the total available. If <c>"auto"</c> is
    /// passed, the column will be the size of its content.
    /// </summary>
    public string? Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>
    /// The size of the column for xs screens, in terms of how many columns it should take up out of the total available. If
    /// <c>"auto"</c> is passed, the column will be the size of its content.
    /// </summary>
    public string? SizeXs { get => GetValue(SizeXsProperty); set => SetValue(SizeXsProperty, value); }

    /// <summary>
    /// The size of the column for sm screens, in terms of how many columns it should take up out of the total available. If
    /// <c>"auto"</c> is passed, the column will be the size of its content.
    /// </summary>
    public string? SizeSm { get => GetValue(SizeSmProperty); set => SetValue(SizeSmProperty, value); }

    /// <summary>
    /// The size of the column for md screens, in terms of how many columns it should take up out of the total available. If
    /// <c>"auto"</c> is passed, the column will be the size of its content.
    /// </summary>
    public string? SizeMd { get => GetValue(SizeMdProperty); set => SetValue(SizeMdProperty, value); }

    /// <summary>
    /// The size of the column for lg screens, in terms of how many columns it should take up out of the total available. If
    /// <c>"auto"</c> is passed, the column will be the size of its content.
    /// </summary>
    public string? SizeLg { get => GetValue(SizeLgProperty); set => SetValue(SizeLgProperty, value); }

    /// <summary>
    /// The size of the column for xl screens, in terms of how many columns it should take up out of the total available. If
    /// <c>"auto"</c> is passed, the column will be the size of its content.
    /// </summary>
    public string? SizeXl { get => GetValue(SizeXlProperty); set => SetValue(SizeXlProperty, value); }

    /// <summary>
    /// The amount to offset the column, in terms of how many columns it should shift to the end of the total available.
    /// </summary>
    public string? Offset { get => GetValue(OffsetProperty); set => SetValue(OffsetProperty, value); }

    /// <summary>
    /// The amount to offset the column for xs screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? OffsetXs { get => GetValue(OffsetXsProperty); set => SetValue(OffsetXsProperty, value); }

    /// <summary>
    /// The amount to offset the column for sm screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? OffsetSm { get => GetValue(OffsetSmProperty); set => SetValue(OffsetSmProperty, value); }

    /// <summary>
    /// The amount to offset the column for md screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? OffsetMd { get => GetValue(OffsetMdProperty); set => SetValue(OffsetMdProperty, value); }

    /// <summary>
    /// The amount to offset the column for lg screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? OffsetLg { get => GetValue(OffsetLgProperty); set => SetValue(OffsetLgProperty, value); }

    /// <summary>
    /// The amount to offset the column for xl screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? OffsetXl { get => GetValue(OffsetXlProperty); set => SetValue(OffsetXlProperty, value); }

    /// <summary>
    /// The amount to push the column, in terms of how many columns it should shift to the end of the total available.
    /// </summary>
    public string? Push { get => GetValue(PushProperty); set => SetValue(PushProperty, value); }

    /// <summary>
    /// The amount to push the column for xs screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? PushXs { get => GetValue(PushXsProperty); set => SetValue(PushXsProperty, value); }

    /// <summary>
    /// The amount to push the column for sm screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? PushSm { get => GetValue(PushSmProperty); set => SetValue(PushSmProperty, value); }

    /// <summary>
    /// The amount to push the column for md screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? PushMd { get => GetValue(PushMdProperty); set => SetValue(PushMdProperty, value); }

    /// <summary>
    /// The amount to push the column for lg screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? PushLg { get => GetValue(PushLgProperty); set => SetValue(PushLgProperty, value); }

    /// <summary>
    /// The amount to push the column for xl screens, in terms of how many columns it should shift to the end of the total
    /// available.
    /// </summary>
    public string? PushXl { get => GetValue(PushXlProperty); set => SetValue(PushXlProperty, value); }

    /// <summary>
    /// The amount to pull the column, in terms of how many columns it should shift to the start of the total available.
    /// </summary>
    public string? Pull { get => GetValue(PullProperty); set => SetValue(PullProperty, value); }

    /// <summary>
    /// The amount to pull the column for xs screens, in terms of how many columns it should shift to the start of the total
    /// available.
    /// </summary>
    public string? PullXs { get => GetValue(PullXsProperty); set => SetValue(PullXsProperty, value); }

    /// <summary>
    /// The amount to pull the column for sm screens, in terms of how many columns it should shift to the start of the total
    /// available.
    /// </summary>
    public string? PullSm { get => GetValue(PullSmProperty); set => SetValue(PullSmProperty, value); }

    /// <summary>
    /// The amount to pull the column for md screens, in terms of how many columns it should shift to the start of the total
    /// available.
    /// </summary>
    public string? PullMd { get => GetValue(PullMdProperty); set => SetValue(PullMdProperty, value); }

    /// <summary>
    /// The amount to pull the column for lg screens, in terms of how many columns it should shift to the start of the total
    /// available.
    /// </summary>
    public string? PullLg { get => GetValue(PullLgProperty); set => SetValue(PullLgProperty, value); }

    /// <summary>
    /// The amount to pull the column for xl screens, in terms of how many columns it should shift to the start of the total
    /// available.
    /// </summary>
    public string? PullXl { get => GetValue(PullXlProperty); set => SetValue(PullXlProperty, value); }
}

/// <summary>How <see cref="RowPanel"/> lays out a column, from <c>col.css</c> and the inline style <c>col.js</c> sets.</summary>
internal enum ColumnKind
{
    /// <summary>No size: <c>flex: 1 1 0; width: 100%; max-width: 100%</c>.</summary>
    Grow,

    /// <summary>A number: <c>flex: 0 0 n%; width: n%; max-width: n%</c>.</summary>
    Fixed,

    /// <summary><c>"auto"</c>: <c>flex: 0 0 auto; width: auto</c>, and <c>max-width: 100%</c>, as <c>auto</c> is invalid there.</summary>
    Auto,

    /// <summary>Not a number: the inline style is invalid, so <c>flex: 0 1 auto; width: auto; max-width: none</c>.</summary>
    Content,
}
