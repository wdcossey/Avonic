using System.Collections;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using Avalonia.Interactivity;

namespace Avonic.Components.Controls;

/// <summary>Ionic <c>presentation</c>: which values the datetime picks.</summary>
public enum DatetimePresentation
{
    /// <summary>Ionic's <c>"date"</c>.</summary>
    Date,
    /// <summary>Ionic's <c>"date-time"</c>.</summary>
    DateTime,
    /// <summary>Ionic's <c>"month"</c>.</summary>
    Month,
    /// <summary>Ionic's <c>"month-year"</c>.</summary>
    MonthYear,
    /// <summary>Ionic's <c>"time"</c>.</summary>
    Time,
    /// <summary>Ionic's <c>"time-date"</c>.</summary>
    TimeDate,
    /// <summary>Ionic's <c>"year"</c>.</summary>
    Year,
}

/// <summary>Ionic <c>size</c>: <c>fixed</c> is at most 350 wide; <c>cover</c> fills its container.</summary>
public enum DatetimeSize
{
    /// <summary>Ionic's <c>"cover"</c>.</summary>
    Cover,
    /// <summary>Ionic's <c>"fixed"</c>.</summary>
    Fixed,
}

/// <summary>
/// Not Ionic's: how the calendar of a grid presentation draws its months, <see cref="AvonicDatetime.CalendarRendering"/>.
/// </summary>
public enum DatetimeCalendarRendering
{
    /// <summary>
    /// Ionic's: the previous, current and next months side by side in a scroller that snaps, which a change of month scrolls and a
    /// swipe drags (126 days).
    /// </summary>
    ScrolledMonths,

    /// <summary>
    /// One month of 42 days, drawn again in place when the month changes: the days fade out and in (none with
    /// <see cref="AvonicConfig.Animated"/> off), and a swipe past a threshold changes the month without following the finger.
    /// </summary>
    SingleGrid,
}

/// <summary>Ionic <c>hourCycle</c>, and Intl's: <c>h11</c> is 0 to 11, <c>h12</c> 1 to 12, <c>h23</c> 0 to 23, <c>h24</c> 1 to 24.</summary>
public enum DatetimeHourCycle
{
    /// <summary>Ionic's <c>"h11"</c>.</summary>
    H11,
    /// <summary>Ionic's <c>"h12"</c>.</summary>
    H12,
    /// <summary>Ionic's <c>"h23"</c>.</summary>
    H23,
    /// <summary>Ionic's <c>"h24"</c>.</summary>
    H24,
}

/// <summary>Ionic <c>DatetimeChangeEventDetail</c>: the value confirmed, or none.</summary>
public sealed class DatetimeChangeEventArgs(RoutedEvent routedEvent, DatetimeValue? value) : RoutedEventArgs(routedEvent)
{
    /// <summary>Ionic <c>value</c>: the value confirmed, one string or a list; null when it was cleared.</summary>
    public DatetimeValue? Value { get; } = value;
}

/// <summary>
/// Ionic's <c>value</c>, <c>string | string[]</c>: one ISO 8601 string, or a list of them with <c>multiple</c>. A string converts
/// to one, and so does text in XAML; a <c>string[]</c> or a list converts to a list. A <see cref="DateTime"/>, a
/// <see cref="DateOnly"/> or a <see cref="TimeOnly"/> converts to the string of its digits, with no zone. Its
/// <see cref="ToString"/> is Ionic's <c>formatValue</c>: a list joined with commas.
/// </summary>
[TypeConverter(typeof(DatetimeValueTypeConverter))]
public readonly struct DatetimeValue : IEquatable<DatetimeValue>
{
    private readonly string? _single;
    private readonly string[]? _list;

    /// <summary>The app's list or date this was read from, for a binding to write back as it is.</summary>
    private readonly object? _source;

    /// <summary>One string. A null one is no value, as Ionic's <c>undefined</c>.</summary>
    public DatetimeValue(string? value)
    {
        _single = value;
    }

    /// <summary>A list of strings.</summary>
    public DatetimeValue(IEnumerable<string> values)
    {
        _list = [.. values ?? throw new ArgumentNullException(nameof(values))];
    }

    private DatetimeValue(string? single, string[]? list, object? source)
    {
        _single = single;
        _list = list;
        _source = source;
    }

    /// <summary>
    /// The value without the app's list, for the app: set elsewhere, it mustn't share that list. A date can't be changed, so it stays.
    /// </summary>
    internal DatetimeValue WithoutSource() => _list is null || _source is null ? this : new(null, _list, null);

    /// <summary>A list from a binding, which <see cref="ToList"/> gives back.</summary>
    internal static DatetimeValue FromSource(IEnumerable<string> source) => new(null, [.. source], source);

    /// <summary>
    /// The list for a property of the type, one of <see cref="DatetimeValueTypeConverter"/>'s. The one this was read from, if it was
    /// read from one: Avalonia writes a changed value back even when the model's own change made it, unless it's the same instance,
    /// and a copy would replace the app's list (#380).
    /// </summary>
    internal object ToList(Type type) =>
        type.IsInstanceOfType(_source) ? _source!
        : type == typeof(List<string>) ? Values.ToList()
        : type == typeof(ObservableCollection<string>) ? new ObservableCollection<string>(Values)
        : Values.ToArray();

    /// <summary>
    /// The value for a <see cref="DateTime"/>, <see cref="DateOnly"/> or <see cref="TimeOnly"/> property: the one this was read
    /// from, with the kind and the fractions its string leaves out, or the string's digits as one, a zone dropped. Null for no value.
    /// False for a list, or a string that isn't one: no day of the month, no time for a <see cref="TimeOnly"/>, an hour 24. A day alone
    /// is its midnight as a <see cref="DateTime"/>.
    /// </summary>
    internal bool TryToDate(Type type, out object? date)
    {
        date = null;
        if (!HasValue)
        {
            return true;
        }

        if (type.IsInstanceOfType(_source))
        {
            date = _source;
        }
        else if (_single is not null && DatetimeUtils.TryReadDate(_single, out var day, out var time))
        {
            date = type == typeof(DateOnly) ? day
                : type == typeof(TimeOnly) ? time
                : day?.ToDateTime(time ?? TimeOnly.MinValue);
        }

        return date is not null;
    }

    /// <summary><c>Array.isArray(value)</c>.</summary>
    public bool IsList => _list is not null;

    /// <summary>The string, or the list's last, as Ionic shows a list's last date.</summary>
    public string? Single => _single ?? (_list is { Length: > 0 } list ? list[^1] : null);

    /// <summary>The list, or the one string as a list of one.</summary>
    public IReadOnlyList<string> Values => _list ?? (_single is null ? [] : [_single]);

    /// <summary>
    /// Ionic's <c>hasValue</c> in <c>processValue</c>: not empty, and not an empty list.
    /// </summary>
    public bool HasValue => _list is { Length: > 0 } || !string.IsNullOrEmpty(_single);

    /// <summary>One string; a null one is no value.</summary>
    public static implicit operator DatetimeValue(string? value) => new(value);

    /// <summary>A list; a null one is no value.</summary>
    public static implicit operator DatetimeValue(string[]? values) => values is null ? new((string?)null) : new(values);

    /// <summary>A list.</summary>
    public static implicit operator DatetimeValue(List<string> values) => new(values);

    /// <summary>
    /// The date and time as they read, <c>2023-06-15T13:47:25</c>, whatever its <see cref="DateTime.Kind"/>. A binding writes it to a
    /// <see cref="DateTime"/> property as it was, its kind and fractions too.
    /// </summary>
    public static implicit operator DatetimeValue(DateTime value) =>
        new(value.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture), null, value);

    /// <summary>The day, <c>2023-06-15</c>.</summary>
    public static implicit operator DatetimeValue(DateOnly value) =>
        new(value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), null, value);

    /// <summary>The time, <c>13:47</c>, as the datetime writes one, or <c>13:47:25</c> if it has seconds.</summary>
    public static implicit operator DatetimeValue(TimeOnly value) =>
        new(value.ToString(value.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture), null, value);

    /// <summary>Whether both are one string, the same, or both lists of the same strings in the same order.</summary>
    public bool Equals(DatetimeValue other) =>
        IsList == other.IsList && (IsList ? _list!.SequenceEqual(other._list!) : _single == other._single);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DatetimeValue other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        if (_list is null)
        {
            return _single?.GetHashCode(StringComparison.Ordinal) ?? 0;
        }

        var hash = new HashCode();
        foreach (var value in _list)
        {
            hash.Add(value);
        }

        return hash.ToHashCode();
    }

    /// <summary>Whether two values are equal, by <see cref="Equals(DatetimeValue)"/>.</summary>
    public static bool operator ==(DatetimeValue left, DatetimeValue right) => left.Equals(right);

    /// <summary>Whether two values differ, by <see cref="Equals(DatetimeValue)"/>.</summary>
    public static bool operator !=(DatetimeValue left, DatetimeValue right) => !left.Equals(right);

    /// <summary>Ionic's <c>formatValue</c>: the string, or the list joined with commas.</summary>
    public override string ToString() => _list is null ? _single ?? string.Empty : string.Join(',', _list);
}

/// <summary>
/// Reads a <see cref="DatetimeValue"/> from XAML and bindings: a string, a <see cref="DateTime"/>, a <see cref="DateOnly"/> or a
/// <see cref="TimeOnly"/> is one value, a list of strings a list. A two-way binding writes it back through this too: to one of those
/// three; to a <c>string[]</c>, a <see cref="List{T}"/> or an <see cref="ObservableCollection{T}"/> of strings, or an interface a
/// <c>string[]</c> has, one value as a list of one; and to a string, a list joined with commas.
/// </summary>
/// <remarks>
/// Not a <see cref="DateTimeOffset"/>: the datetime's value has no offset, so what the user picks would come back with the machine's.
/// </remarks>
public sealed class DatetimeValueTypeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || IsDate(sourceType) || typeof(IEnumerable<string>).IsAssignableFrom(sourceType)
        || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => value switch
    {
        string text => new DatetimeValue(text),
        DateTime date => (DatetimeValue)date,
        DateOnly date => (DatetimeValue)date,
        TimeOnly time => (DatetimeValue)time,
        IEnumerable<string> list => DatetimeValue.FromSource(list),
        _ => base.ConvertFrom(context, culture, value),
    };

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || IsDate(destinationType) || IsList(destinationType) || base.CanConvertTo(context, destinationType);

    /// <summary>
    /// The value as the type. One that isn't a date of the type comes back as it is, a <see cref="DatetimeValue"/>, rather than as an
    /// exception: a binding can't set the property to that, so it has its error, where Avalonia's reflection binding lets a
    /// converter's exception out, into the click that chose the value.
    /// </summary>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
        value is not DatetimeValue v ? base.ConvertTo(context, culture, value, destinationType)
        : destinationType == typeof(string) ? v.ToString()
        : IsDate(destinationType) ? v.TryToDate(Nullable.GetUnderlyingType(destinationType) ?? destinationType, out var date) ? date : v
        : IsList(destinationType) ? v.ToList(destinationType)
        : base.ConvertTo(context, culture, value, destinationType);

    private static bool IsDate(Type? type) =>
        type == typeof(DateTime) || type == typeof(DateOnly) || type == typeof(TimeOnly)
        || type == typeof(DateTime?) || type == typeof(DateOnly?) || type == typeof(TimeOnly?);

    /// <summary>The lists a value converts to. The types are named, so a trimmed app needs nothing kept.</summary>
    private static bool IsList(Type? type) =>
        type == typeof(List<string>) || type == typeof(ObservableCollection<string>)
        || (typeof(IEnumerable).IsAssignableFrom(type) && type.IsAssignableFrom(typeof(string[])));
}

/// <summary>
/// Ionic's <c>dayValues</c>, <c>monthValues</c>, <c>yearValues</c>, <c>hourValues</c> and <c>minuteValues</c>, <c>number |
/// number[] | string</c>: a number, numbers, or text such as <c>"0,15,30,45"</c>, read by Ionic's <c>convertToArrayOfNumbers</c>
/// (brackets and white space removed, split at commas, what isn't a number dropped).
/// </summary>
[TypeConverter(typeof(DatetimeValueListTypeConverter))]
public readonly struct DatetimeValueList : IEquatable<DatetimeValueList>, IEnumerable<int>
{
    private readonly int[]? _values;

    /// <summary>Initializes a new instance of the <see cref="DatetimeValueList"/> struct.</summary>
    public DatetimeValueList(IEnumerable<int> values)
    {
        _values = [.. values];
    }

    /// <summary>The numbers, as <c>convertToArrayOfNumbers</c> gives them.</summary>
    public IReadOnlyList<int> Values => _values ?? [];

    /// <summary>One number.</summary>
    public static implicit operator DatetimeValueList(int value) => new([value]);

    /// <summary>The numbers.</summary>
    public static implicit operator DatetimeValueList(int[] values) => new(values);

    /// <summary>Text such as <c>"0,15,30,45"</c>, read by <see cref="Parse"/>.</summary>
    public static implicit operator DatetimeValueList(string text) => Parse(text);

    /// <summary>Ionic's reading of a string.</summary>
    public static DatetimeValueList Parse(string text) => new(DatetimeUtils.ConvertToArrayOfNumbers(text));

    /// <summary>Whether both hold the same numbers in the same order.</summary>
    public bool Equals(DatetimeValueList other) => Values.SequenceEqual(other.Values);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is DatetimeValueList other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var value in Values)
        {
            hash.Add(value);
        }

        return hash.ToHashCode();
    }

    /// <summary>Whether two lists are equal, by <see cref="Equals(DatetimeValueList)"/>.</summary>
    public static bool operator ==(DatetimeValueList left, DatetimeValueList right) => left.Equals(right);

    /// <summary>Whether two lists differ, by <see cref="Equals(DatetimeValueList)"/>.</summary>
    public static bool operator !=(DatetimeValueList left, DatetimeValueList right) => !left.Equals(right);

    /// <summary>Enumerates <see cref="Values"/>.</summary>
    public IEnumerator<int> GetEnumerator() => Values.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <inheritdoc/>
    public override string ToString() => string.Join(',', Values);
}

/// <summary>Reads a <see cref="DatetimeValueList"/> from XAML: text, or a number.</summary>
public sealed class DatetimeValueListTypeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(int) || sourceType == typeof(int[]) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => value switch
    {
        string text => DatetimeValueList.Parse(text),
        int n => (DatetimeValueList)n,
        int[] list => (DatetimeValueList)list,
        _ => base.ConvertFrom(context, culture, value),
    };
}

/// <summary>
/// Ionic <c>DatetimeHighlightStyle</c>: a day's text colour, background colour and border, as CSS text (<c>"#800080"</c>,
/// <c>"rgb(255, 192, 203)"</c>, <c>"1px solid green"</c>). A colour Avalonia can't read, or a border it can't, is ignored.
/// </summary>
public class DatetimeHighlightStyle
{
    /// <summary>Ionic <c>textColor</c>: the day's text colour, as CSS text.</summary>
    public string? TextColor { get; init; }

    /// <summary>Ionic <c>backgroundColor</c>: the day's background colour, as CSS text.</summary>
    public string? BackgroundColor { get; init; }

    /// <summary>Ionic <c>border</c>: the day's border, as CSS's shorthand, such as <c>"1px solid green"</c>.</summary>
    public string? Border { get; init; }
}

/// <summary>Ionic <c>DatetimeHighlight</c>: a date, <c>"2023-06-05"</c>, and its style.</summary>
public sealed class DatetimeHighlight : DatetimeHighlightStyle
{
    /// <summary>Ionic <c>date</c>: the day, as an ISO 8601 date string such as <c>"2023-06-05"</c>.</summary>
    public required string Date { get; init; }
}

/// <summary>
/// Ionic's <c>highlightedDates</c>, <c>DatetimeHighlight[] | ((dateIsoString: string) => DatetimeHighlightStyle | undefined)</c>:
/// a list of dates, or a callback given each day's ISO string.
/// </summary>
public readonly struct DatetimeHighlightedDates
{
    /// <summary>Initializes a new instance of the <see cref="DatetimeHighlightedDates"/> struct.</summary>
    public DatetimeHighlightedDates(IReadOnlyList<DatetimeHighlight> dates)
    {
        Dates = dates ?? throw new ArgumentNullException(nameof(dates));
    }

    /// <summary>Initializes a new instance of the <see cref="DatetimeHighlightedDates"/> struct.</summary>
    public DatetimeHighlightedDates(Func<string, DatetimeHighlightStyle?> callback)
    {
        Callback = callback ?? throw new ArgumentNullException(nameof(callback));
    }

    /// <summary>The dates to highlight, each with its style; null when this is a <see cref="Callback"/>.</summary>
    public IReadOnlyList<DatetimeHighlight>? Dates { get; }

    /// <summary>
    /// Ionic's <c>DatetimeHighlightCallback</c>: given a day's ISO 8601 date string, its style, or null for none. Null when this is
    /// a list of <see cref="Dates"/>.
    /// </summary>
    public Func<string, DatetimeHighlightStyle?>? Callback { get; }

    /// <summary>A list of dates.</summary>
    public static implicit operator DatetimeHighlightedDates(DatetimeHighlight[] dates) => new(dates);

    /// <summary>A list of dates.</summary>
    public static implicit operator DatetimeHighlightedDates(List<DatetimeHighlight> dates) => new(dates);

    /// <summary>A callback.</summary>
    public static implicit operator DatetimeHighlightedDates(Func<string, DatetimeHighlightStyle?> callback) => new(callback);
}

/// <summary>Ionic <c>FormatOptions</c>: how the header's date (<c>Date</c>) and the time button's time (<c>Time</c>) are written.</summary>
public sealed class DatetimeFormatOptions
{
    /// <summary>Ionic <c>date</c>: how the header's date is written.</summary>
    public DateTimeFormatOptions? Date { get; init; }

    /// <summary>Ionic <c>time</c>: how the time button's time is written.</summary>
    public DateTimeFormatOptions? Time { get; init; }
}

/// <summary>Intl's <c>narrow</c>, <c>short</c> and <c>long</c>, for <c>weekday</c> and <c>era</c>.</summary>
public enum DateTimeFormatText
{
    /// <summary>Intl's <c>"narrow"</c>: the shortest form, such as <c>T</c> for Thursday.</summary>
    Narrow,
    /// <summary>Intl's <c>"short"</c>: an abbreviation, such as <c>Thu</c>.</summary>
    Short,
    /// <summary>Intl's <c>"long"</c>: the full name, such as <c>Thursday</c>.</summary>
    Long,
}

/// <summary>Intl's <c>numeric</c> and <c>2-digit</c>.</summary>
public enum DateTimeFormatNumber
{
    /// <summary>Intl's <c>"numeric"</c>: the number as it is, such as <c>5</c>.</summary>
    Numeric,
    /// <summary>Intl's <c>"2-digit"</c>: two digits, such as <c>05</c>.</summary>
    TwoDigit,
}

/// <summary>Intl's <c>month</c>: <c>numeric</c>, <c>2-digit</c>, <c>narrow</c>, <c>short</c>, <c>long</c>.</summary>
public enum DateTimeFormatMonth
{
    /// <summary>Intl's <c>"numeric"</c>: the month's number, such as <c>6</c>.</summary>
    Numeric,
    /// <summary>Intl's <c>"2-digit"</c>: the month's number in two digits, such as <c>06</c>.</summary>
    TwoDigit,
    /// <summary>Intl's <c>"narrow"</c>: the shortest form, such as <c>J</c>.</summary>
    Narrow,
    /// <summary>Intl's <c>"short"</c>: an abbreviation, such as <c>Jun</c>.</summary>
    Short,
    /// <summary>Intl's <c>"long"</c>: the full name, such as <c>June</c>.</summary>
    Long,
}

/// <summary>Intl's <c>dateStyle</c> and <c>timeStyle</c>.</summary>
public enum DateTimeFormatStyle
{
    /// <summary>Intl's <c>"full"</c>: the locale's fullest form.</summary>
    Full,
    /// <summary>Intl's <c>"long"</c>.</summary>
    Long,
    /// <summary>Intl's <c>"medium"</c>.</summary>
    Medium,
    /// <summary>Intl's <c>"short"</c>: the locale's shortest form.</summary>
    Short,
}

/// <summary>
/// Intl's <c>DateTimeFormatOptions</c>, the ones Avonic writes: each field is shown when it's set, in the locale's order, as Intl
/// does. Written by .NET's <c>CultureInfo</c>, not by Intl; see <c>docs/components/ion-datetime/README.md</c>.
/// </summary>
public sealed class DateTimeFormatOptions
{
    /// <summary>Intl's <c>weekday</c>: how the day of the week is written; null leaves it out.</summary>
    public DateTimeFormatText? Weekday { get; init; }

    /// <summary>Intl's <c>era</c>: how the era is written; null leaves it out.</summary>
    public DateTimeFormatText? Era { get; init; }

    /// <summary>Intl's <c>year</c>: how the year is written; null leaves it out.</summary>
    public DateTimeFormatNumber? Year { get; init; }

    /// <summary>Intl's <c>month</c>: how the month is written; null leaves it out.</summary>
    public DateTimeFormatMonth? Month { get; init; }

    /// <summary>Intl's <c>day</c>: how the day of the month is written; null leaves it out.</summary>
    public DateTimeFormatNumber? Day { get; init; }

    /// <summary>Intl's <c>hour</c>: how the hour is written; null leaves it out.</summary>
    public DateTimeFormatNumber? Hour { get; init; }

    /// <summary>Intl's <c>minute</c>: how the minute is written; null leaves it out.</summary>
    public DateTimeFormatNumber? Minute { get; init; }

    /// <summary>Intl's <c>second</c>: how the second is written; null leaves it out.</summary>
    public DateTimeFormatNumber? Second { get; init; }

    /// <summary>
    /// Intl's <c>hour12</c>: true for a 12-hour clock, false for a 24-hour one; null is the locale's. When set, it wins over
    /// <see cref="HourCycle"/>.
    /// </summary>
    public bool? Hour12 { get; init; }

    /// <summary>Intl's <c>hourCycle</c>; null is the locale's.</summary>
    public DatetimeHourCycle? HourCycle { get; init; }

    /// <summary>Intl's <c>dateStyle</c>: the locale's date in a preset form, in place of the fields; null for none.</summary>
    public DateTimeFormatStyle? DateStyle { get; init; }

    /// <summary>Intl's <c>timeStyle</c>: the locale's time in a preset form, in place of the fields; null for none.</summary>
    public DateTimeFormatStyle? TimeStyle { get; init; }

    /// <summary>Not supported, as in Ionic: a warning, and ignored.</summary>
    public string? TimeZone { get; init; }

    /// <summary>Not supported, as in Ionic: a warning, and ignored.</summary>
    public string? TimeZoneName { get; init; }

    internal bool HasDateField => Weekday is not null || Era is not null || Year is not null || Month is not null || Day is not null;

    internal bool HasTimeField => Hour is not null || Minute is not null || Second is not null;
}
