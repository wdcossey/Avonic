using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Behaviors;
using static Avonic.Components.Tests.Controls.AvonicDatetimeCaptureTests;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// A view model's <see cref="DateTime"/>, <see cref="DateOnly"/> and <see cref="TimeOnly"/> bound to the datetime's <c>value</c>,
/// <c>min</c> and <c>max</c> (#455), which are Ionic's ISO 8601 strings: <c>parse.js</c>' <c>parseDate</c> reads the wall clock as
/// written and drops the zone, and <c>convertDataToISO</c> writes <c>YYYY-MM-DDTHH:mm:00</c>. Each through a reflection binding and
/// a compiled one, which convert differently.
/// </summary>
public class DatetimeDatesTests
{
    /// <summary>With what the datetime has no place for: seconds, fractions and a kind.</summary>
    private static readonly DateTime June15 = new DateTime(2023, 6, 15, 13, 47, 25, DateTimeKind.Utc).AddTicks(1234567);

    private sealed class Model<T>(T start) : INotifyPropertyChanged
    {
        private T _when = start;

        public event PropertyChangedEventHandler? PropertyChanged;

        public T When
        {
            get => _when;
            set
            {
                Sets++;
                _when = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(When)));
            }
        }

        /// <summary>How many times it was set, by the binding or by the app.</summary>
        public int Sets { get; private set; }

        public BindingBase Binding(bool compiled, BindingMode mode = BindingMode.TwoWay) => compiled
            ? CompiledBinding.Create<Model<T>, T>(m => m.When, source: this, mode: mode)
            : new Binding(nameof(When)) { Source = this, Mode = mode };
    }

    private static AvonicDatetime Bound<T>(Model<T> model, bool compiled, DatetimePresentation presentation = DatetimePresentation.DateTime)
    {
        // A binding holds its source weakly, so the control holds it.
        var datetime = new AvonicDatetime { Presentation = presentation, Tag = model };
        datetime.Bind(AvonicDatetime.ValueProperty, model.Binding(compiled));
        return datetime;
    }

    private static DatetimeCalendarDay Day(AvonicDatetime datetime, int day) =>
        datetime.CalendarMonths!.Months[1].Days.First(d => d.IsVisible && !d.IsPadding && !d.IsAdjacent && d.Parts.Day == day);

    private static string MonthShown(AvonicDatetime datetime) => Part<TextBlock>(datetime, "PART_MonthYearText").Text!;

    private static void Click(Scene scene, Control target)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        AvonicPickerColumnTests.Click(scene, Box(target, scene.Window).Center);
    }

    private static string? Error(AvonicDatetime datetime) =>
        DataValidationErrors.GetErrors(datetime)?.Select(error => error is Exception e ? e.Message : error?.ToString()).FirstOrDefault();

    /// <summary>The same digits, fractions and kind: <see cref="DateTime"/>'s own equality leaves the kind out.</summary>
    private static void Same(DateTime expected, DateTime actual)
    {
        Assert.Equal(expected.Ticks, actual.Ticks);
        Assert.Equal(expected.Kind, actual.Kind);
    }

    // ── value ────────────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_DateTime_Shows_Its_Digits_And_Gets_The_Users_Choice(bool compiled) => Run((scene, clock) =>
    {
        var model = new Model<DateTime>(June15);
        var datetime = Show(scene, clock, Bound(model, compiled));
        var changes = new List<string?>();
        datetime.IonChange += (_, e) => changes.Add(e.Value?.ToString());

        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.True(Day(datetime, 15).IsActive);
        Assert.Equal("2023-06-15T13:47:25", datetime.Value.ToString());
        Assert.Equal(0, model.Sets);

        // convertDataToISO: the time shown, its seconds 00, and no zone.
        Click(scene, Day(datetime, 22));
        Same(new DateTime(2023, 6, 22, 13, 47, 0, DateTimeKind.Unspecified), model.When);
        Assert.Equal(1, model.Sets);
        Assert.Equal(["2023-06-22T13:47:00"], changes);
        Assert.Null(Error(datetime));
    });

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_DateOnly_Shows_Its_Day_And_Gets_The_Users_Choice(bool compiled) => Run((scene, clock) =>
    {
        var model = new Model<DateOnly>(new DateOnly(2023, 6, 15));
        var datetime = Show(scene, clock, Bound(model, compiled, DatetimePresentation.Date));
        Assert.True(Day(datetime, 15).IsActive);
        Assert.Equal("2023-06-15", datetime.Value.ToString());

        Click(scene, Day(datetime, 22));
        Assert.Equal(new DateOnly(2023, 6, 22), model.When);
        Assert.Equal(1, model.Sets);
        Assert.Null(Error(datetime));
    });

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_TimeOnly_Shows_Its_Time_And_Gets_The_Users_Choice(bool compiled) => Run((scene, clock) =>
    {
        var model = new Model<TimeOnly>(new TimeOnly(13, 47, 25));
        var datetime = Show(scene, clock, Bound(model, compiled, DatetimePresentation.Time));
        Assert.Equal("13:47:25", datetime.Value.ToString());

        var hours = datetime.Wheel!.Items.OfType<AvonicPickerColumn>().First();
        Click(scene, hours.Items.OfType<AvonicPickerColumnOption>().First(option => Equals(option.Value, 14)));
        Settle(clock, 600);
        Assert.Equal(new TimeOnly(14, 47), model.When);
        Assert.Equal("14:47", datetime.Value.ToString());
        Assert.Null(Error(datetime));
    });

    /// <summary>A nullable one with nothing: nothing selected, a choice is written, and Clear writes null.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Nullable_One_Starts_And_Ends_With_None(bool compiled) => Run((scene, clock) =>
    {
        Check(new Model<DateTime?>(null), new DateTime(2023, 6, 22, 10, 0, 0));
        Check(new Model<DateOnly?>(null), new DateOnly(2023, 6, 22));
        Check(new Model<TimeOnly?>(null), new TimeOnly(10, 0));

        void Check<T>(Model<T?> model, T expected) where T : struct
        {
            var datetime = Show(scene, clock, Bound(model, compiled));
            Assert.Null(datetime.Value);
            Assert.DoesNotContain(datetime.CalendarMonths!.Months[1].Days, day => day.IsActive);
            Click(scene, Day(datetime, 22));
            Assert.Equal(expected, model.When);

            datetime.SetCurrentValue(AvonicDatetime.ValueProperty, null);
            Assert.Null(model.When);
            Assert.Null(Error(datetime));
        }
    });

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Clearing_One_That_Cannot_Be_Null_Is_An_Error_And_Leaves_The_Model(bool compiled)
    {
        var model = new Model<DateTime>(June15);
        var datetime = Bound(model, compiled);
        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, null);
        Same(June15, model.When);
        Assert.NotNull(Error(datetime));

        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, "2023-06-22T09:30:00");
        Same(new DateTime(2023, 6, 22, 9, 30, 0), model.When);
        Assert.Null(Error(datetime));
    }

    /// <summary>
    /// Avalonia writes a converted value back whenever the target changes, by the app's own change of the model too (#380): what the
    /// digits leave out, the kind and the fractions, would be lost though the user did nothing.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Date_The_App_Sets_Is_Not_Written_Back_Changed(bool compiled)
    {
        var model = new Model<DateTime>(June15);
        var datetime = Bound(model, compiled);
        var next = June15.AddDays(3);
        model.When = next;
        Assert.Equal("2023-06-18T13:47:25", datetime.Value.ToString());
        Same(next, model.When);
        Assert.Equal(1, model.Sets);

        // The same digits with another fraction and kind: nothing to show, and nothing written.
        var other = DateTime.SpecifyKind(next.AddTicks(1), DateTimeKind.Local);
        model.When = other;
        Same(other, model.When);
        Assert.Equal(2, model.Sets);

        var time = new Model<TimeOnly>(default);
        Bound(time, compiled);
        time.When = new TimeOnly(9, 30, 15, 250);
        Assert.Equal(new TimeOnly(9, 30, 15, 250), time.When);
        Assert.Equal(1, time.Sets);
    }

    /// <summary>
    /// <c>parseDate</c> reads a zone and drops it. .NET's own parse of these gives the machine's time, a different one on another
    /// machine.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("2023-06-15T23:47:00Z")]
    [InlineData("2023-06-15T23:47:00+10:00")]
    [InlineData("2023-06-15T23:47:00-11")]
    [InlineData("2023-06-15T23:47")]
    [InlineData("+002023-06-15T23:47:00")]
    public void Text_With_A_Zone_Is_Written_As_Its_Wall_Clock(string text)
    {
        foreach (var compiled in new[] { false, true })
        {
            Assert.Equal(new DateTime(2023, 6, 15, 23, 47, 0), Written<DateTime>(text, compiled).Model);
            Assert.Equal(DateTimeKind.Unspecified, Written<DateTime>(text, compiled).Model.Kind);
            Assert.Equal(new DateOnly(2023, 6, 15), Written<DateOnly>(text, compiled).Model);
            Assert.Equal(new TimeOnly(23, 47), Written<TimeOnly>(text, compiled).Model);
        }
    }

    [AvaloniaFact]
    public void Text_Keeps_The_Seconds_And_Milliseconds_It_Has_And_A_Day_Alone_Is_Its_Midnight()
    {
        Assert.Equal(new DateTime(2023, 6, 15, 13, 47, 25, 123), Written<DateTime>("2023-06-15T13:47:25.123", true).Model);
        Assert.Equal(new TimeOnly(13, 47, 25, 123), Written<TimeOnly>("13:47:25.123Z", true).Model);
        Assert.Equal(new DateTime(2023, 6, 15), Written<DateTime>("2023-06-15", true).Model);
        Assert.Equal(DateTime.MinValue, Written<DateTime>("0001-01-01T00:00:00", true).Model);
    }

    /// <summary>
    /// What isn't one of the type leaves the model as it was, with an error on the datetime, and never throws: a reflection binding
    /// doesn't catch what a converter throws, which would come out of the user's click.
    /// </summary>
    [AvaloniaTheory]
    [InlineData("2023", true, true, true)]
    [InlineData("2023-06", true, true, true)]
    [InlineData("2023T10:00", true, true, false)]
    [InlineData("09:30", true, true, false)]
    [InlineData("2023-06-15", false, false, true)]
    [InlineData("2023-06-15T24:00:00", true, true, true)]
    [InlineData("24:00", true, true, true)]
    [InlineData("12:60", true, true, true)]
    [InlineData("12:00:60", true, true, true)]
    [InlineData("2023-02-29", true, true, true)]
    [InlineData("2023-13-01", true, true, true)]
    [InlineData("2023-00-10", true, true, true)]
    [InlineData("0000-01-01", true, true, true)]
    [InlineData("-000001-01-01", true, true, true)]
    [InlineData("+012023-01-01", true, true, true)]
    [InlineData("6/15/2023", true, true, true)]
    [InlineData("tomorrow", true, true, true)]
    [InlineData("2023-06-05,2023-06-09", true, true, true)]
    public void Text_That_Is_Not_One_Is_An_Error_And_Leaves_The_Model(string text, bool dateTime, bool dateOnly, bool timeOnly)
    {
        DatetimeValue value = text.Contains(',', StringComparison.Ordinal) ? text.Split(',') : text;
        foreach (var compiled in new[] { false, true })
        {
            Check<DateTime>(dateTime);
            Check<DateOnly>(dateOnly);
            Check<TimeOnly>(timeOnly);

            void Check<T>(bool refused) where T : struct
            {
                var (model, error, sets) = Written<T>(value, compiled);
                Assert.Equal((refused, refused ? 0 : 1), (error is not null, sets));
                Assert.Equal(refused, model.Equals(default(T)));

                // The same for a nullable one, which isn't cleared.
                var nullable = new Model<T?>(default(T));
                var datetime = Bound(nullable, compiled);
                datetime.SetCurrentValue(AvonicDatetime.ValueProperty, value);
                Assert.Equal(refused, Error(datetime) is not null);
                Assert.Equal(refused, default(T).Equals(nullable.When));
            }
        }
    }

    /// <summary>
    /// An empty string or list isn't a date, so it's an error, and never the year 1: only null is written as null. A binding asks the
    /// converter for the type under a nullable one, so it can't tell which the property is.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_Empty_Value_Is_An_Error_And_Leaves_The_Model(bool compiled)
    {
        foreach (var empty in new DatetimeValue[] { "", (string?)null, Array.Empty<string>() })
        {
            var model = new Model<DateTime?>(June15);
            var datetime = Bound(model, compiled);
            datetime.SetCurrentValue(AvonicDatetime.ValueProperty, empty);
            Same(June15, model.When!.Value);
            Assert.NotNull(Error(datetime));

            var required = new Model<DateTime>(June15);
            datetime = Bound(required, compiled);
            datetime.SetCurrentValue(AvonicDatetime.ValueProperty, empty);
            Same(June15, required.When);
            Assert.NotNull(Error(datetime));
        }
    }

    private static (T Model, string? Error, int Sets) Written<T>(DatetimeValue value, bool compiled) where T : struct
    {
        var model = new Model<T>(default);
        var datetime = Bound(model, compiled);
        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, value);
        if (model.Sets == 0)
        {
            Assert.Equal(value, datetime.Value);
        }

        return (model.When, Error(datetime), model.Sets);
    }

    /// <summary>An unset property that can't be null is the year 1, which is shown as any other, and a choice goes on from it.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(DatetimeCalendarRendering.SingleGrid)]
    public void An_Unset_DateTime_Shows_The_Year_One(DatetimeCalendarRendering rendering) => Run((scene, clock) =>
    {
        var model = new Model<DateTime>(default);
        var datetime = Bound(model, true);
        datetime.CalendarRendering = rendering;
        Show(scene, clock, datetime);
        Assert.StartsWith("January", MonthShown(datetime), StringComparison.Ordinal);
        Assert.Equal(new DatetimeParts(1, 1, 1, 0, 0, "am"), Assert.Single(datetime.ActiveParts));

        model.When = new DateTime(2023, 6, 15, 9, 30, 0);
        Settle(clock, 800);
        Assert.Equal("June 2023", MonthShown(datetime));
    });

    /// <summary>A date is written in the ISO calendar and digits whatever the culture: the Thai and Saudi years aren't 2023.</summary>
    [AvaloniaTheory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    [InlineData("fa-IR")]
    [InlineData("en-US")]
    public void The_Culture_Does_Not_Change_The_Digits(string culture) => Run((_, _) =>
    {
        var model = new Model<DateTime>(June15);
        var datetime = Bound(model, false);
        Assert.Equal("2023-06-15T13:47:25", datetime.Value.ToString());
        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, "2023-06-22T13:47:00");
        Assert.Equal(new DateTime(2023, 6, 22, 13, 47, 0), model.When);
        Assert.Equal("2023-06-15", Bound(new Model<DateOnly>(new DateOnly(2023, 6, 15)), false).Value.ToString());
        Assert.Equal("13:47:25", Bound(new Model<TimeOnly>(new TimeOnly(13, 47, 25)), false).Value.ToString());
    }, culture: culture);

    /// <summary>
    /// Refused both ways, with an error: what's written has no offset, so a choice would come back with the machine's, another
    /// moment. A list of dates isn't converted either.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_DateTimeOffset_And_A_List_Of_Dates_Are_Refused(bool compiled)
    {
        Check(new DateTimeOffset(2023, 6, 15, 23, 47, 0, TimeSpan.FromHours(10)), "System.DateTimeOffset");
        Check(new List<DateTime> { June15 }, "System.DateTime");
        Check(new[] { new DateOnly(2023, 6, 15) }, "System.DateOnly");

        void Check<T>(T start, string named)
        {
            var model = new Model<T>(start);
            var datetime = Bound(model, compiled);
            Assert.Null(datetime.Value);
            Assert.Contains(named, Error(datetime), StringComparison.Ordinal);

            datetime.SetCurrentValue(AvonicDatetime.ValueProperty, "2023-06-22T09:30:00");
            Assert.Equal(start, model.When);
            Assert.Equal(0, model.Sets);
            Assert.Contains(named, Error(datetime), StringComparison.Ordinal);
        }
    }

    // ── min and max ──────────────────────────────────────────────────────────────────────────

    /// <summary>The limits a view model gives, in a culture that writes a date another way.</summary>
    [AvaloniaTheory]
    [InlineData("en-US", false)]
    [InlineData("en-GB", true)]
    [InlineData("th-TH", false)]
    public void Min_And_Max_Take_Dates(string culture, bool compiled) => Run((scene, clock) =>
    {
        Check(new DateOnly(2023, 6, 10), new DateOnly(2023, 6, 20));
        Check(new DateTime(2023, 6, 10, 8, 0, 0, DateTimeKind.Utc), new DateTime(2023, 6, 20, 17, 15, 0, DateTimeKind.Local));
        Check<DateOnly?>(new DateOnly(2023, 6, 10), new DateOnly(2023, 6, 20));

        void Check<T>(T from, T to)
        {
            Model<T> min = new(from), max = new(to);
            var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15T13:47:00", Locale = "en-US", Tag = (min, max) };
            datetime.Bind(AvonicDatetime.MinProperty, min.Binding(compiled, BindingMode.OneWay));
            datetime.Bind(AvonicDatetime.MaxProperty, max.Binding(compiled, BindingMode.OneWay));
            Show(scene, clock, datetime);
            Assert.Equal([10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20], EnabledDays(datetime));
        }
    }, culture: culture);

    private static IEnumerable<int?> EnabledDays(AvonicDatetime datetime) =>
        datetime.CalendarMonths!.Months[1].Days.Where(d => d.IsVisible && !d.IsPadding && !d.IsAdjacent && !d.IsDayDisabled).Select(d => d.Parts.Day);

    [AvaloniaFact]
    public void Min_Follows_The_Model_And_Null_Is_No_Limit() => Run((scene, clock) =>
    {
        var min = new Model<DateTime?>(null);
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15", Tag = min };
        datetime.Bind(AvonicDatetime.MinProperty, min.Binding(true, BindingMode.OneWay));
        Show(scene, clock, datetime);
        Assert.Equal(30, EnabledDays(datetime).Count());
        min.When = new DateTime(2023, 6, 12);
        Settle(clock, 100);
        Assert.Equal(12, EnabledDays(datetime).First());
        min.When = null;
        Settle(clock, 100);
        Assert.Equal(30, EnabledDays(datetime).Count());
    });

    /// <summary>
    /// Compared by the digits, to the minute, as Ionic compares its parts: a kind, seconds and fractions on either side don't matter.
    /// </summary>
    [AvaloniaFact]
    public void The_Value_Is_Compared_With_Min_And_Max_By_Its_Digits() => Run((scene, clock) =>
    {
        using var log = new ErrorLog();
        Model<DateTime> min = new(June15.AddSeconds(30)), max = new(DateTime.SpecifyKind(June15, DateTimeKind.Local)), value = new(June15);
        var datetime = Bound(value, true);
        datetime.Bind(AvonicDatetime.MinProperty, min.Binding(true, BindingMode.OneWay));
        datetime.Bind(AvonicDatetime.MaxProperty, max.Binding(true, BindingMode.OneWay));
        Show(scene, clock, datetime);
        Assert.Equal(0, log.Logged("[ion-datetime]"));
        Click(scene, Day(datetime, 15));
        Assert.Equal(new DateTime(2023, 6, 15, 13, 47, 0), value.When);
    });

    /// <summary>
    /// <c>parseMaxParts</c> gives a day alone its last minute, and one with a time that time: a <see cref="DateTime"/> at midnight
    /// leaves only 0:00 of its day, where a <see cref="DateOnly"/> leaves the whole of it.
    /// </summary>
    [AvaloniaFact]
    public void A_DateTime_Max_Ends_At_Its_Time_And_A_DateOnly_Max_At_The_End_Of_Its_Day() => Run((scene, clock) =>
    {
        Assert.Equal("2023-06-20T13:47:00", PickedOnTheLastDay(new DateOnly(2023, 6, 20)));
        Assert.Equal("2023-06-20T00:00:00", PickedOnTheLastDay(new DateTime(2023, 6, 20)));

        string PickedOnTheLastDay<T>(T limit)
        {
            var max = new Model<T>(limit);
            var datetime = new AvonicDatetime { Value = "2023-06-15T13:47:00", Tag = max };
            datetime.Bind(AvonicDatetime.MaxProperty, max.Binding(true, BindingMode.OneWay));
            Show(scene, clock, datetime);
            Click(scene, Day(datetime, 20));
            return datetime.Value.ToString()!;
        }
    });

    /// <summary>
    /// <c>parseMinParts</c> and <c>parseMaxParts</c> give a time alone this year's first or last day, so it limits the hours of no other:
    /// a <see cref="TimeOnly"/> does what Ionic's <c>"09:00"</c> does.
    /// </summary>
    [AvaloniaFact]
    public void A_TimeOnly_Limit_Is_On_The_Years_First_Or_Last_Day() => Run((scene, clock) =>
    {
        Assert.Equal(24, Hours("2023-06-15T13:47:00"));
        Assert.Equal(15, Hours("2023-01-01T13:47:00"));
        Assert.Equal(18, Hours("2023-12-31T13:47:00"));

        int Hours(string value)
        {
            var datetime = new AvonicDatetime
            {
                Presentation = DatetimePresentation.Time, HourCycle = DatetimeHourCycle.H23, Value = value, Min = new TimeOnly(9, 0), Max = new TimeOnly(17, 0),
            };
            Show(scene, clock, datetime);
            return datetime.Wheel!.Items.OfType<AvonicPickerColumn>().First().Items.Count;
        }
    });

    /// <summary><c>valueChanged</c> calls <c>processValue</c> only for a value: what was selected stays shown until <c>reset()</c>.</summary>
    [AvaloniaFact]
    public void Null_From_The_Model_Is_No_Value_But_Leaves_The_Day_Shown_Until_Reset() => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(June15);
        var datetime = Show(scene, clock, Bound(model, true));
        model.When = null;
        Settle(clock, 100);
        Assert.Null(datetime.Value);
        Assert.True(Day(datetime, 15).IsActive);
        datetime.Reset();
        Settle(clock, 100);
        Assert.DoesNotContain(datetime.CalendarMonths!.Months[1].Days, day => day.IsActive);
        Assert.Null(model.When);
    });

    /// <summary>What <c>min</c> took before it took dates: text of any precision, and nothing at all, which isn't warned about.</summary>
    [AvaloniaFact]
    public void Min_And_Max_Still_Take_Ionics_Strings() => Run((scene, clock) =>
    {
        using var log = new ErrorLog();
        string? none = null;
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15", Min = none, Max = none };
        Show(scene, clock, datetime);
        Assert.Equal(30, EnabledDays(datetime).Count());
        Assert.Equal(0, log.Logged("[ion-datetime]"));

        datetime.Min = "2023-06-10T08:00Z";
        datetime.Max = "2023-06";
        Settle(clock, 100);
        Assert.Equal((10, 21), (EnabledDays(datetime).First(), EnabledDays(datetime).Count()));

        datetime.Min = "6/10/2023";
        Settle(clock, 100);
        Assert.Equal(30, EnabledDays(datetime).Count());
        Assert.Equal(1, log.Logged("[ion-datetime] - Unable to parse date string"));

        // A list isn't a limit: Ionic's min is a string.
        datetime.Min = new[] { "2023-06-10", "2023-06-12" };
        Settle(clock, 100);
        Assert.Equal(30, EnabledDays(datetime).Count());
        Assert.Equal(2, log.Logged("[ion-datetime] - Unable to parse date string"));
    });

    /// <summary>
    /// Avalonia formats only what goes to a string or an object, so a <c>StringFormat</c> made for the string these were does nothing,
    /// and a number isn't a year.
    /// </summary>
    [AvaloniaFact]
    public void A_Limits_StringFormat_Is_Ignored_And_A_Number_Is_No_Limit()
    {
        using var log = new ErrorLog();
        var datetime = new AvonicDatetime();
        datetime.Bind(AvonicDatetime.MaxProperty, new Binding { Source = new DateTime(2023, 6, 20), StringFormat = "{0:yyyy-MM-dd}" });
        Assert.Equal("2023-06-20T00:00:00", datetime.Max.ToString());
        Assert.Equal(0, log.Logged("An error occurred binding"));

        datetime.Bind(AvonicDatetime.MinProperty, new Binding { Source = 2023 });
        Assert.Null(datetime.Min);
        Assert.Equal(1, log.Logged("An error occurred binding"));
    }

    /// <summary>As an attribute and in a style's setter, which XAML converts from text.</summary>
    [AvaloniaFact]
    public void Min_And_Max_Are_Text_In_Xaml() => Run((scene, clock) =>
    {
        var xaml = (ResourceDictionary)new ResourceInclude((Uri?)null)
        {
            Source = new Uri("avares://Avonic.Components.Tests/Controls/DatetimeLimitsUsage.axaml"),
        }.Loaded;
        var written = Show(scene, clock, (AvonicDatetime)xaml["Test.Datetime.Limits"]!);
        Assert.Equal((10, 11), (EnabledDays(written).First(), EnabledDays(written).Count()));

        var styled = new AvonicDatetime { Theme = (ControlTheme)xaml["Test.Datetime.LimitsTheme"]! };
        scene.Window.Content = styled;
        Settle(clock, 100);
        Assert.Equal(("2023-06", "2023-06-20T17:15"), (styled.Min.ToString(), styled.Max.ToString()));
    });

    /// <summary>A refused limit is none, and Avalonia's log says so: <c>Min</c> and <c>Max</c> show no validation errors.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_DateTimeOffset_Is_No_Limit_And_Is_Logged(bool compiled) => Run((scene, clock) =>
    {
        using var log = new ErrorLog();
        var min = new Model<DateTimeOffset>(new DateTimeOffset(2023, 6, 10, 0, 0, 0, TimeSpan.Zero));
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15", Tag = min };
        datetime.Bind(AvonicDatetime.MinProperty, min.Binding(compiled, BindingMode.OneWay));
        Show(scene, clock, datetime);
        Assert.Null(datetime.Min);
        Assert.Equal(30, EnabledDays(datetime).Count());
        Assert.Equal(1, log.Logged("An error occurred binding"));
    });

    // ── The value in code ────────────────────────────────────────────────────────────────────

    /// <summary>Each converts, a nullable one with nothing to no value, and the view model gets the date itself.</summary>
    [AvaloniaFact]
    public void A_Date_Set_In_Code_Is_The_Value_And_Reaches_The_Model_As_It_Is()
    {
        var model = new Model<DateTime?>(null);
        var datetime = Bound(model, true);
        datetime.SetCurrentValue(AvonicDatetime.ValueProperty, June15);
        Assert.Equal("2023-06-15T13:47:25", datetime.Value.ToString());
        Same(June15, model.When!.Value);

        // A copy of it too, as a date can't be changed.
        var other = new Model<DateTime>(default);
        Bound(other, true).SetCurrentValue(AvonicDatetime.ValueProperty, datetime.Value);
        Same(June15, other.When);

        datetime = new AvonicDatetime { Value = new DateOnly(2023, 6, 15), Min = new DateTime(2023, 6, 1), Max = new DateOnly(2023, 7, 1) };
        Assert.Equal(("2023-06-15", "2023-06-01T00:00:00", "2023-07-01"), (datetime.Value.ToString(), datetime.Min.ToString(), datetime.Max.ToString()));
        datetime.Value = new TimeOnly(9, 30);
        Assert.Equal("09:30", datetime.Value.ToString());
        datetime.Value = (DateTime?)null;
        Assert.Null(datetime.Value);
    }

    /// <summary>One type's date is another's by its digits, where it has what the other needs.</summary>
    [AvaloniaFact]
    public void A_Date_Is_Written_To_Another_Type_By_Its_Digits()
    {
        Assert.Equal(new DateOnly(2023, 6, 15), Written<DateOnly>(June15, true).Model);
        Assert.Equal(new TimeOnly(13, 47, 25), Written<TimeOnly>(June15, true).Model);
        Assert.Equal(new DateTime(2023, 6, 15), Written<DateTime>(new DateOnly(2023, 6, 15), true).Model);
        Assert.NotNull(Written<DateTime>(new TimeOnly(9, 30), true).Error);
        Assert.NotNull(Written<TimeOnly>(new DateOnly(2023, 6, 15), true).Error);

        var text = new Model<string?>(null);
        Bound(text, true).SetCurrentValue(AvonicDatetime.ValueProperty, June15);
        Assert.Equal("2023-06-15T13:47:25", text.When);
    }

    /// <summary>Equal by the text, as Ionic's strings are: a date is its string, and its kind and fractions aren't part of the value.</summary>
    [Fact]
    public void A_Date_Equals_Its_String()
    {
        DatetimeValue date = June15, local = DateTime.SpecifyKind(June15.AddTicks(5), DateTimeKind.Local), text = "2023-06-15T13:47:25";
        Assert.Equal(text, date);
        Assert.Equal(local, date);
        Assert.Equal(text.GetHashCode(), date.GetHashCode());
        Assert.NotEqual(date, June15.AddSeconds(1));
        Assert.False(date.IsList);
        Assert.Equal(["2023-06-15T13:47:25"], date.Values);
    }

    /// <summary><c>ion-datetime-button</c> writes the datetime's value, a date's as a string's.</summary>
    [AvaloniaFact]
    public void The_Datetime_Button_Shows_A_Bound_Date() => Run((scene, clock) =>
    {
        var model = new Model<DateTime>(June15);
        var (button, _) = AvonicDatetimeButtonTests.Stage(scene, clock, Bound(model, true));
        Assert.Equal(("Jun 15, 2023", "1:47 PM"), Texts());
        model.When = new DateTime(2023, 7, 4, 9, 30, 0);
        Settle(clock, 100);
        Assert.Equal(("Jul 4, 2023", "9:30 AM"), Texts());

        (string?, string?) Texts() => (Text(AvonicDatetimeButtonTests.DateButton(button)), Text(AvonicDatetimeButtonTests.TimeButton(button)));

        static string? Text(Control native) => native.GetVisualDescendants().OfType<TextBlock>().First().Text;
    });
}
