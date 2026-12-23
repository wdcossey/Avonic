using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.TextFormatting;
using Avalonia.Media.Transformation;

namespace Avonic.Components.Behaviors;

/// <summary>
/// CSS values Avalonia has no equivalent for, used in themes through a <c>MultiBinding</c>, whose values
/// can be <c>{DynamicResource}</c>. See <c>docs/components/ion-item/PLAN.md</c>.
/// </summary>
public static class Css
{
    /// <summary>
    /// <c>var(--a, var(--b, c))</c>: the first value that's set. For <c>currentColor</c>, the last
    /// value is the host's <c>Foreground</c>. An invalid variable counts as unset, as it does in CSS.
    /// </summary>
    public static readonly IMultiValueConverter Var = new VarConverter();

    /// <summary>
    /// <c>1.25em</c>: the first value is the font size, and the factor is the second value or the
    /// <c>ConverterParameter</c>.
    /// </summary>
    public static readonly IMultiValueConverter Em = new EmConverter();

    /// <summary>Four padding variables, in the order start, top, end, bottom, as a <see cref="Thickness"/>.</summary>
    public static readonly IMultiValueConverter Box = new BoxConverter();

    /// <summary>
    /// <c>calc(var(--padding-start) + var(--ion-safe-area-left, 0px))</c>: as <see cref="Box"/>, then
    /// <c>Avonic.SafeAreaLeft</c>, <c>Avonic.SafeAreaRight</c> and the <c>FlowDirection</c>, which swaps them. The
    /// <c>ConverterParameter</c> says where they're added: <c>Start</c>, <c>End</c> or <c>Both</c>. A <see cref="Thickness"/>
    /// mirrors with the flow, so its first value is the start edge in both directions.
    /// </summary>
    public static readonly IMultiValueConverter SafeAreaBox = new SafeAreaBoxConverter();

    /// <summary>
    /// <c>line-height: 1</c>. CSS splits a line's leading above and below the text, and Avalonia keeps a line with a
    /// smaller <c>LineHeight</c> at the top, which puts the text about 3 px low in a 36 px button. So this moves the
    /// text up by half the leading, without changing its box: as its <c>Margin</c>, or its <c>Padding</c> where it has a margin of
    /// its own. The values are the <c>TextBlock</c>'s font family, weight, size and line height. A line with room for the text
    /// gives none, as Avalonia centres the text in it.
    /// </summary>
    public static readonly IMultiValueConverter HalfLeading = new HalfLeadingConverter();

    /// <summary>
    /// <c>line-height: normal</c> as Chromium works it out, for a <c>LineHeight</c>: the font's ascent, descent and line gap, each
    /// rounded, which for Roboto is 16 at 14 px, 19 at 16 px and 24 at 20 px. The values are the text's font family, weight and
    /// size. A fixed <c>LineHeight</c> cuts the text of a font whose own line is taller.
    /// </summary>
    public static readonly IMultiValueConverter NormalLineHeight = new NormalLineHeightConverter();

    /// <summary>The percentage in <c>translateY(50%)</c>, as a fraction such as <c>0.5</c>. A style can ease it.</summary>
    public static readonly AttachedProperty<double> TranslateYProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, double>("TranslateY", typeof(Css));

    /// <summary>The factor in <c>scale(0.75)</c>. A style can ease it.</summary>
    public static readonly AttachedProperty<double> ScaleProperty =
        AvaloniaProperty.RegisterAttached<StyledElement, double>("Scale", typeof(Css), 1);

    /// <summary>
    /// <c>translateY(50%) scale(0.75)</c>: the values are the element's height, which is what the
    /// percentage is of, then <see cref="TranslateYProperty"/> and <see cref="ScaleProperty"/>. Ease those
    /// two, not the result: in CSS a change of size moves the element at once, and only a change of the
    /// percentage eases.
    /// </summary>
    public static readonly IMultiValueConverter TranslateScale = new TranslateScaleConverter();

    /// <summary>
    /// <c>rgba(var(--a, var(--b)), n)</c>: the first value that's set, a <see cref="Color"/> or a solid brush's colour, at the
    /// alpha in the <c>ConverterParameter</c>, rounded to a byte as Chromium rounds it, as a <see cref="Color"/> or a brush. As
    /// with <c>rgba()</c>, the alpha replaces any in the colour, and with no parameter it's opaque. A first set value that's
    /// neither, such as a gradient, is an invalid <c>rgba()</c>, so it gives nothing.
    /// </summary>
    public static readonly IMultiValueConverter Rgba = new RgbaConverter();

    /// <summary>
    /// <c>rgba(var(--a, var(--b)), var(--alpha))</c>: as <see cref="Rgba"/>, with the alpha the last value, a number from a
    /// resource, so that a theme key can restyle it. An alpha that isn't a number leaves the colour opaque.
    /// </summary>
    public static readonly IMultiValueConverter RgbaVar = new RgbaVarConverter();

    /// <summary>
    /// <c>calc(0px - var(--a, var(--b)))</c>: the first value that's set, a number, negated. As a <see cref="Thickness"/>, the
    /// <c>ConverterParameter</c> names its one side, <c>Start</c>, <c>Top</c>, <c>End</c> or <c>Bottom</c>, and the others are 0; a
    /// <see cref="Thickness"/> mirrors with the flow, so <c>Start</c> is the start edge in both directions. A first set value that
    /// isn't a finite number is an invalid <c>calc()</c>, so it gives nothing.
    /// </summary>
    public static readonly IMultiValueConverter Negate = new NegateConverter();

    /// <summary>
    /// <c>line-height: normal</c> as Chromium works it out for a typeface's primary font at a size, for code: the line's part above
    /// its baseline and below it. Chromium rounds the font's ascent, descent and line gap each, scaled to the size (Skia's
    /// <c>SkScalarRoundToScalar</c>), and the line is their sum, the gap shared as half-leading: its smaller half above, the larger
    /// below. 13 + 3 at 14 px Roboto (gap 0), 15 + 4 at 16 px, where Avalonia's own line heights are 16.41 and 18.75; Liberation
    /// Sans, whose gap is 67 of 2048, is 10 + 2 at 11 px and 16 + 5 at 18 px (measured). The loading's message and spinner box,
    /// and the textarea's lines, read it, and a theme through <see cref="NormalLineHeight"/>.
    /// </summary>
    internal static (double Ascent, double Descent) NormalLine(Typeface typeface, double fontSize) =>
        NormalLine(typeface.GlyphTypeface.Metrics, fontSize);

    /// <summary>
    /// <see cref="NormalLine(Typeface, double)"/> from a font's metrics in design units (its ascent above the baseline, negative as
    /// Avalonia gives it), at a size.
    /// </summary>
    internal static (double Ascent, double Descent) NormalLine(FontMetrics metrics, double fontSize)
    {
        var scale = fontSize / metrics.DesignEmHeight;
        static double Round(double value) => Math.Floor(value + 0.5);
        var a = Round(Math.Abs((double)metrics.Ascent) * scale);
        var d = Round(Math.Abs((double)metrics.Descent) * scale);
        var gap = Round(Math.Max(0, metrics.LineGap) * scale);
        var above = Math.Floor(gap / 2);
        return (a + above, d + gap - above);
    }

    /// <summary>Whether a value from a <c>{DynamicResource}</c> or a binding counts as set: not null, unset or <see cref="CssUnset"/>.</summary>
    internal static bool IsSet(object? value) =>
        value is not (null or CssUnset) && !ReferenceEquals(value, AvaloniaProperty.UnsetValue);

    private sealed class NegateConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.FirstOrDefault(IsSet) is not double value || !double.IsFinite(value))
            {
                return AvaloniaProperty.UnsetValue;
            }

            if (!typeof(Thickness).IsAssignableFrom(targetType))
            {
                return -value;
            }

            return parameter switch
            {
                "Start" => new Thickness(-value, 0, 0, 0),
                "Top" => new Thickness(0, -value, 0, 0),
                "End" => new Thickness(0, 0, -value, 0),
                "Bottom" => new Thickness(0, 0, 0, -value),
                _ => AvaloniaProperty.UnsetValue,
            };
        }
    }

    private sealed class RgbaConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            var color = values.FirstOrDefault(IsSet) switch
            {
                Color value => value,
                ISolidColorBrush brush => brush.Color,
                _ => (Color?)null,
            };
            if (color is not { } rgb)
            {
                return AvaloniaProperty.UnsetValue;
            }

            var alpha = parameter is null ? 1 : System.Convert.ToDouble(parameter, CultureInfo.InvariantCulture);
            var result = Color.FromArgb((byte)Math.Round(Math.Clamp(alpha, 0, 1) * 255), rgb.R, rgb.G, rgb.B);
            return typeof(IBrush).IsAssignableFrom(targetType) ? new ImmutableSolidColorBrush(result) : result;
        }
    }

    private sealed class RgbaVarConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count == 0)
            {
                return AvaloniaProperty.UnsetValue;
            }

            var alpha = values[^1] is double value && double.IsFinite(value) ? value : 1;
            return Rgba.Convert(values.Take(values.Count - 1).ToList(), targetType, alpha, culture);
        }
    }

    private sealed class TranslateScaleConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values is not [double height, double fraction, double scale])
            {
                return AvaloniaProperty.UnsetValue;
            }

            var builder = TransformOperations.CreateBuilder(2);
            builder.AppendScale(scale, scale);
            builder.AppendTranslate(0, height * fraction);
            return builder.Build();
        }
    }

    private sealed class VarConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            foreach (var value in values)
            {
                if (IsSet(value))
                {
                    return value;
                }
            }

            return AvaloniaProperty.UnsetValue;
        }
    }

    private sealed class EmConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            var factor = values.Count > 1 ? values[1] : parameter;
            return values.Count > 0 && values[0] is double size && IsSet(factor)
                ? size * System.Convert.ToDouble(factor, CultureInfo.InvariantCulture)
                : AvaloniaProperty.UnsetValue;
        }
    }

    private sealed class SafeAreaBoxConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values is not [double start, double top, double end, double bottom, double left, double right, FlowDirection flow])
            {
                return AvaloniaProperty.UnsetValue;
            }

            var rtl = flow == FlowDirection.RightToLeft;
            var side = parameter as string;
            return new Thickness(
                start + (side is "Start" or "Both" ? (rtl ? right : left) : 0),
                top,
                end + (side is "End" or "Both" ? (rtl ? left : right) : 0),
                bottom);
        }
    }

    private sealed class HalfLeadingConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values is not [FontFamily family, FontWeight weight, double fontSize, double lineHeight] || double.IsNaN(lineHeight))
            {
                return AvaloniaProperty.UnsetValue;
            }

            var metrics = new Typeface(family, weight: weight).GlyphTypeface.Metrics;
            var natural = (double)metrics.LineSpacing / metrics.DesignEmHeight * fontSize;
            var halfLeading = Math.Max(0, natural - lineHeight) / 2;
            return new Thickness(0, -halfLeading, 0, halfLeading);
        }
    }

    private sealed class NormalLineHeightConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values is not [FontFamily family, FontWeight weight, double fontSize])
            {
                return AvaloniaProperty.UnsetValue;
            }

            var (ascent, descent) = NormalLine(new Typeface(family, weight: weight), fontSize);
            return ascent + descent;
        }
    }

    private sealed class BoxConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture) =>
            values is [double start, double top, double end, double bottom]
                ? new Thickness(start, top, end, bottom)
                : AvaloniaProperty.UnsetValue;
    }
}

/// <summary>
/// A variable that isn't set: the value of a token that falls back to something else in Ionic. An Avonic
/// key always has a value, so this is what lets <see cref="Css.Var"/> move on.
/// </summary>
public sealed class CssUnset;
