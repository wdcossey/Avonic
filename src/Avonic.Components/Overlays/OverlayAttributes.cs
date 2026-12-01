using System.Globalization;

namespace Avonic.Components.Overlays;

/// <summary>
/// What the alert, the action sheet, the toast and the loading read from an <c>htmlAttributes</c> dictionary (and the alert's
/// inputs from <c>attributes</c>), as Stencil writes each value when Ionic spreads it on an element (<c>setAccessor</c>), measured
/// in Chromium with Ionic's own alert and toast:
/// <list type="bullet">
/// <item>A key that's an attribute and not a property of the element (<c>aria-label</c>, <c>readonly</c>, <c>maxlength</c>):
/// missing, null and <c>false</c> leave it out, <c>true</c> is an empty attribute, and anything else is its text
/// (<see cref="Text"/>). <see cref="Read"/>.</item>
/// <item><c>id</c>, a property of every element, set on a part (the alert's wrapper and inputs, a toast's or an action sheet's
/// button): its text, so <c>true</c> is <c>"true"</c> and <c>false</c> is <c>"false"</c>; null leaves it out. On the host (the
/// toast, the loading, the action sheet), Stencil writes the attribute after the property, as for any other key.
/// <see cref="Id"/>.</item>
/// </list>
/// <c>disabled</c> sets the element's property, so it's read as JavaScript's truthiness, by <c>AlertClasses.IsTrue</c>.
/// </summary>
internal static class OverlayAttributes
{
    /// <summary>
    /// The attribute the spread writes for the key: null when it's missing, null or <c>false</c>; empty for <c>true</c>; else its
    /// <see cref="Text"/>, which can be empty. The overlays' native buttons take an <c>aria-label</c> through it as their name, an
    /// empty one too: their peers name them by their text then, as a browser skips an empty <c>aria-label</c>.
    /// </summary>
    public static string? Read(IReadOnlyDictionary<string, object?>? attributes, string key) =>
        attributes is not null && attributes.TryGetValue(key, out var value) ? AttributeText(value) : null;

    /// <summary>
    /// The key is there as an attribute, whatever its value: what a boolean attribute such as <c>readonly</c> means, where
    /// <c>""</c>, <c>0</c> and <c>"false"</c> count, and only missing, null and <c>false</c> don't.
    /// </summary>
    public static bool Has(IReadOnlyDictionary<string, object?>? attributes, string key) => Read(attributes, key) is not null;

    /// <summary>
    /// <c>id</c>, the element's <c>AutomationId</c>: null when it isn't there or is empty, as an empty <c>id</c> names nothing.
    /// <paramref name="onHost"/>: the dictionary is spread on the overlay's host, where <c>true</c> is an empty attribute and
    /// <c>false</c> none, rather than on one of its parts, where the property makes them <c>"true"</c> and <c>"false"</c>.
    /// </summary>
    public static string? Id(IReadOnlyDictionary<string, object?>? attributes, bool onHost) =>
        attributes is not null && attributes.TryGetValue("id", out var value)
            ? NonEmpty(onHost ? AttributeText(value) : Text(value))
            : null;

    /// <summary>
    /// <c>aria-label</c>, the element's name: null when it isn't there or is empty, as an empty <c>aria-label</c> is skipped
    /// when the browser names the element.
    /// </summary>
    public static string? AriaLabel(IReadOnlyDictionary<string, object?>? attributes) => NonEmpty(Read(attributes, "aria-label"));

    /// <summary>
    /// The value itself is the string given, as Ionic's <c>htmlAttributes?.role === 'radio'</c> compares it before any spread:
    /// a value that isn't a string never matches.
    /// </summary>
    public static bool Is(IReadOnlyDictionary<string, object?>? attributes, string key, string value) =>
        attributes is not null && attributes.TryGetValue(key, out var given) && given is string text && text == value;

    /// <summary>
    /// JavaScript's <c>String(value)</c>, null for null: a boolean is <c>true</c> or <c>false</c>, a <see cref="double"/> or a
    /// <see cref="float"/> is written as JavaScript writes a number (<c>1.5</c>, <c>1e+21</c>, <c>1e-7</c>, from the shortest
    /// digits that read back as the same value), and anything else in the invariant culture.
    /// </summary>
    public static string? Text(object? value) => value switch
    {
        null => null,
        string s => s,
        bool b => b ? "true" : "false",
        double d => JsNumber(d, d.ToString("R", CultureInfo.InvariantCulture)),
        float f => JsNumber(f, f.ToString("R", CultureInfo.InvariantCulture)),
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString(),
    };

    private static string? AttributeText(object? value) => value switch
    {
        null or false => null,
        true => "",
        _ => Text(value),
    };

    private static string? NonEmpty(string? text) => text is { Length: > 0 } ? text : null;

    /// <summary>ECMAScript's <c>Number::toString</c>, from .NET's shortest round-trip digits.</summary>
    private static string JsNumber(double value, string roundTrip)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsInfinity(value))
        {
            return value > 0 ? "Infinity" : "-Infinity";
        }

        if (value == 0)
        {
            return "0";
        }

        // roundTrip is [-]digits[.digits][E(+|-)exponent]: take the significant digits s (k of them) and n, where the value is
        // 0.s × 10^n.
        var negative = roundTrip.StartsWith('-');
        var body = negative ? roundTrip[1..] : roundTrip;
        var exponent = 0;
        var e = body.IndexOfAny(['E', 'e']);
        if (e >= 0)
        {
            exponent = int.Parse(body[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            body = body[..e];
        }

        var point = body.IndexOf('.');
        var integerDigits = point >= 0 ? point : body.Length;
        var digits = body.Replace(".", "", StringComparison.Ordinal);
        var leading = digits.Length - digits.TrimStart('0').Length;
        digits = digits.Trim('0');
        var k = digits.Length;
        var n = integerDigits - leading + exponent;

        string text;
        if (k <= n && n <= 21)
        {
            text = digits + new string('0', n - k);
        }
        else if (0 < n && n <= 21)
        {
            text = digits[..n] + "." + digits[n..];
        }
        else if (-6 < n && n <= 0)
        {
            text = "0." + new string('0', -n) + digits;
        }
        else
        {
            var power = n - 1;
            var sign = power < 0 ? "-" : "+";
            text = (k == 1 ? digits : digits[..1] + "." + digits[1..]) + "e" + sign + Math.Abs(power).ToString(CultureInfo.InvariantCulture);
        }

        return negative ? "-" + text : text;
    }
}
