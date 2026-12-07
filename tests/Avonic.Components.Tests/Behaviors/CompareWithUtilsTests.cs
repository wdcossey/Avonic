using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Logging;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Behaviors;

/// <summary>
/// <c>compareWith</c> as a property name (Ionic's <c>compareOptions</c>, <c>utils/forms/compare-with-utils.js</c>):
/// <c>currentValue[compareWith] === compareValue[compareWith]</c>, where a value without the property reads as
/// <c>undefined</c>, so two such values compare equal; and, Avonic's own, a log naming the type that has no such property
/// (#349): Ionic's examples write <c>'id'</c>, C# has <c>Id</c>, and a trimmed app can lose a property no code of its own reads.
/// </summary>
public class CompareWithUtilsTests
{
    // A type of each test's own: a type and a name are logged once per process.
    private sealed record SelectValue(int Id);

    private sealed record RadioValue(int Id);

    private sealed record OnceValue(int Id);

    private sealed record NoNearName(int Code);

    private sealed record LateValue(int Id);

    private enum PlainValue
    {
        One,
    }

    [AvaloniaFact]
    public void A_Select_Compares_A_Missing_Property_As_Undefined_And_Logs_The_Type()
    {
        var sink = new WarningSink();
        using (sink.Listen())
        {
            var select = new AvonicSelect
            {
                CompareWith = "id",
                Items =
                {
                    new AvonicSelectOption { Value = new SelectValue(1), Content = "One" },
                    new AvonicSelectOption { Value = new SelectValue(2), Content = "Two" },
                },
            };
            select.Value = new SelectValue(2);

            // undefined === undefined: the first option matches, as Ionic's textForValue finds it.
            Assert.Equal("One", select.DisplayText);
        }

        var logged = Assert.Single(sink.About(typeof(SelectValue)));
        Assert.Equal("ion-select", logged.Values[0]);
        Assert.Equal("id", logged.Values[1]);
        Assert.Contains("did you mean \"Id\"", (string?)logged.Values[3]);
    }

    [AvaloniaFact]
    public void A_Radio_Group_Compares_A_Missing_Property_As_Undefined_And_Logs_The_Type()
    {
        var sink = new WarningSink();
        using (sink.Listen())
        {
            var one = new AvonicRadio { Value = new RadioValue(1) };
            var two = new AvonicRadio { Value = new RadioValue(2) };
            var group = new AvonicRadioGroup { CompareWith = "id", Items = { one, two }, Value = new RadioValue(2) };
            using var scene = new Scene(group);

            // Each radio's checked is compareOptions(value, radio.value): undefined === undefined checks both.
            Assert.Contains(":checked", one.Classes);
            Assert.Contains(":checked", two.Classes);
        }

        var logged = Assert.Single(sink.About(typeof(RadioValue)));
        Assert.Equal("ion-radio-group", logged.Values[0]);
        Assert.Equal("id", logged.Values[1]);
    }

    [AvaloniaFact]
    public void A_Type_And_A_Name_Are_Logged_Once_And_A_Found_Property_Not_At_All()
    {
        var sink = new WarningSink();
        using (sink.Listen())
        {
            for (var i = 0; i < 3; i++)
            {
                Assert.Null(CompareWithUtils.Read(new OnceValue(i), "id", this, "ion-select"));
                Assert.Equal(i, CompareWithUtils.Read(new OnceValue(i), "Id", this, "ion-select"));
            }

            Assert.Null(CompareWithUtils.Read(new NoNearName(1), "id", this, "ion-select"));
            Assert.Null(CompareWithUtils.Read(PlainValue.One, "id", this, "ion-select"));
        }

        Assert.Single(sink.About(typeof(OnceValue)));
        // With no name that differs only in case, the hint is the trimmer's.
        Assert.Contains("trimmed", (string?)Assert.Single(sink.About(typeof(NoNearName))).Values[3]);
        // A plain value has no properties: the trimmer isn't why.
        Assert.Contains("plain value", (string?)Assert.Single(sink.About(typeof(PlainValue))).Values[3]);
    }

    [AvaloniaFact]
    public void A_Type_Missed_Before_Anything_Listened_Is_Logged_Once_Something_Does()
    {
        var previous = Logger.Sink;
        Logger.Sink = null;
        try
        {
            Assert.Null(CompareWithUtils.Read(new LateValue(1), "id", this, "ion-select"));
        }
        finally
        {
            Logger.Sink = previous;
        }

        var sink = new WarningSink();
        using (sink.Listen())
        {
            Assert.Null(CompareWithUtils.Read(new LateValue(1), "id", this, "ion-select"));
        }

        Assert.Single(sink.About(typeof(LateValue)));
    }

    [AvaloniaFact]
    public void A_Dictionary_Is_Read_By_Its_Key_Generic_Or_Not_And_Not_Logged()
    {
        var sink = new WarningSink();
        using (sink.Listen())
        {
            var values = new Dictionary<string, object?> { ["id"] = 1 };
            Assert.Equal(1, CompareWithUtils.Read(values, "id", this, "ion-select"));
            Assert.Null(CompareWithUtils.Read(values, "Id", this, "ion-select"));
            Assert.Null(CompareWithUtils.Read(null, "id", this, "ion-select"));

            // A JavaScript object's nearest: an ExpandoObject, and a read-only dictionary that isn't an IDictionary.
            var expando = new System.Dynamic.ExpandoObject();
            ((IDictionary<string, object?>)expando)["id"] = 2;
            Assert.Equal(2, CompareWithUtils.Read(expando, "id", this, "ion-select"));
            IReadOnlyDictionary<string, object?> readOnly = new ReadOnlyEntries(new Dictionary<string, object?> { ["id"] = 3 });
            Assert.Equal(3, CompareWithUtils.Read(readOnly, "id", this, "ion-select"));
        }

        Assert.DoesNotContain(sink.Logged, entry => entry.Template.Contains("compareWith"));
    }

    /// <summary>A read-only dictionary that is nothing else.</summary>
    private sealed class ReadOnlyEntries(IReadOnlyDictionary<string, object?> inner) : IReadOnlyDictionary<string, object?>
    {
        public object? this[string key] => inner[key];

        public IEnumerable<string> Keys => inner.Keys;

        public IEnumerable<object?> Values => inner.Values;

        public int Count => inner.Count;

        public bool ContainsKey(string key) => inner.ContainsKey(key);

        public bool TryGetValue(string key, out object? value) => inner.TryGetValue(key, out value);

        public IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => inner.GetEnumerator();

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>The warnings logged while it listens, with their property values.</summary>
    private sealed class WarningSink : ILogSink
    {
        private ILogSink? _previous;

        public List<(string Template, object?[] Values)> Logged { get; } = [];

        public IDisposable Listen()
        {
            _previous = Logger.Sink;
            Logger.Sink = this;
            return new Restore(() => Logger.Sink = _previous);
        }

        /// <summary>What was logged about the type.</summary>
        public IEnumerable<(string Template, object?[] Values)> About(Type type) =>
            Logged.Where(entry => entry.Values.Length > 2 && Equals(entry.Values[2], type));

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) => Logged.Add((messageTemplate, []));

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Logged.Add((messageTemplate, propertyValues));

        private sealed class Restore(Action action) : IDisposable
        {
            public void Dispose() => action();
        }
    }
}
