using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Overlays;
using static Avonic.Components.Tests.Controls.AvonicDatetimeCaptureTests;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Not Ionic's (#470): a value the app sets back to null clears the selection, as <c>reset()</c> does, where <c>datetime.js</c>'s
/// <c>valueChanged</c> calls <c>processValue</c> only for a value and leaves the day selected. What the datetime writes itself is
/// Ionic's still: <c>confirm()</c> with nothing selected writes no value and moves nothing. Today is 2023-06-20 10:00.
/// </summary>
public class DatetimeClearedValueTests
{
    private const string March10 = "2023-03-10T13:47:00";

    private sealed class Model<T>(T start, Func<T, T>? accept = null) : INotifyPropertyChanged
    {
        private T _when = start;

        public event PropertyChangedEventHandler? PropertyChanged;

        public T When
        {
            get => _when;
            set
            {
                _when = accept is null ? value : accept(value);
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(When)));
            }
        }
    }

    private static AvonicDatetime Bound<T>(Model<T> model, AvonicDatetime datetime)
    {
        // A binding holds its source weakly, so the control holds it.
        datetime.Tag = model;
        datetime.Bind(AvonicDatetime.ValueProperty, CompiledBinding.Create<Model<T>, T>(m => m.When, source: model, mode: BindingMode.TwoWay));
        return datetime;
    }

    private static IEnumerable<DatetimeCalendarDay> Days(AvonicDatetime datetime) =>
        (datetime.UsesSingleGrid ? datetime.CalendarGrid! : datetime.CalendarMonths!.Months[1]).Days.Where(d => d.IsVisible && !d.IsPadding && !d.IsAdjacent);

    private static DatetimeCalendarDay Day(AvonicDatetime datetime, int day) => Days(datetime).First(d => d.Parts.Day == day);

    private static int?[] ActiveDays(AvonicDatetime datetime) => [.. Days(datetime).Where(d => d.IsActive).Select(d => d.Parts.Day)];

    private static string MonthShown(AvonicDatetime datetime) => Part<TextBlock>(datetime, "PART_MonthYearText").Text!;

    /// <summary>What each wheel shows chosen.</summary>
    private static string Wheels(AvonicDatetime datetime) =>
        string.Join(" ", datetime.Wheel!.Items.OfType<AvonicPickerColumn>().Select(c => c.Value));

    private static void Click(Scene scene, Visual target)
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Dispatcher.UIThread.RunJobs();
        AvonicPickerColumnTests.Click(scene, Box(target, scene.Window).Center);
    }

    private static List<string> Changes(AvonicDatetime datetime)
    {
        var changes = new List<string>();
        datetime.IonChange += (_, e) => changes.Add(e.Value?.ToString() ?? "undefined");
        return changes;
    }

    // ── The app's null ───────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(false, false, DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(true, false, DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(false, true, DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(true, true, DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(true, false, DatetimeCalendarRendering.SingleGrid)]
    [InlineData(true, true, DatetimeCalendarRendering.SingleGrid)]
    public void Null_Selects_Nothing_And_Shows_Todays_Month_As_Reset_Does(bool bound, bool buttons, DatetimeCalendarRendering rendering) => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 3, 10, 13, 47, 0));
        var datetime = new AvonicDatetime { ShowDefaultButtons = buttons, CalendarRendering = rendering };
        if (bound)
        {
            Bound(model, datetime);
        }
        else
        {
            datetime.Value = March10;
        }

        Show(scene, clock, datetime);
        var changes = Changes(datetime);
        Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));

        if (bound)
        {
            model.When = null;
        }
        else
        {
            datetime.Value = null;
        }

        Assert.Null(datetime.Value);
        Assert.Empty(datetime.ActiveParts);
        Settle(clock, 800);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Empty(changes);

        // Done, or confirm(), has no old date to bring back.
        datetime.Confirm();
        Assert.Null(datetime.Value);
        Assert.Equal(["undefined"], changes);
        if (bound)
        {
            Assert.Null(model.When);
        }

        // And a value again is selected again.
        datetime.Value = March10;
        Settle(clock, 800);
        Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
    });

    /// <summary>The days have no circle but today's ring, and the header shows today, as with no value from the start.</summary>
    [AvaloniaFact]
    public void Null_Looks_As_No_Value_From_The_Start() => Run((scene, clock) =>
    {
        AvonicDatetime Dated(string? value) => Show(scene, clock, new AvonicDatetime
        {
            Presentation = DatetimePresentation.Date, Value = value, ShowDefaultTitle = true, ShowDefaultButtons = true,
        });

        var datetime = Dated("2023-06-15");
        datetime.Value = null;
        Settle(clock, 800);
        Save(scene, "avonic-datetime-cleared.png");
        var header = Part<TextBlock>(datetime, "PART_DatetimeSelectedDate").Text;
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal(Part<TextBlock>(Dated(null), "PART_DatetimeSelectedDate").Text, header);
    });

    /// <summary>What a user picked and hasn't confirmed goes with the value it was to replace, as it does for a new value.</summary>
    [AvaloniaFact]
    public void Null_Discards_A_Pick_Waiting_For_Done() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15", ShowDefaultButtons = true });
        Click(scene, Day(datetime, 22));
        Assert.Equal([22], ActiveDays(datetime));
        datetime.Value = null;
        Settle(clock, 100);
        Assert.Empty(ActiveDays(datetime));
        Assert.False(datetime.HasUnconfirmedSelection);
        Click(scene, Part<AvonicButton>(datetime, "PART_ConfirmButton"));
        Assert.Null(datetime.Value);

        // Null over null is no change, so a pick waits on; Reset() drops it.
        Click(scene, Day(datetime, 22));
        datetime.Value = null;
        Assert.Equal([22], ActiveDays(datetime));
        datetime.Reset();
        Assert.Empty(ActiveDays(datetime));
    });

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Null_And_An_Empty_List_Clear_Several_Dates(bool empty, bool buttons) => Run((scene, clock) =>
    {
        var model = new Model<List<string>?>(["2023-03-05", "2023-03-09"]);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime
        {
            Presentation = DatetimePresentation.Date, Multiple = true, ShowDefaultTitle = true, ShowDefaultButtons = buttons,
        }));
        Assert.Equal([5, 9], ActiveDays(datetime));
        model.When = empty ? [] : null;
        Settle(clock, 800);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Equal("0 days", Part<TextBlock>(datetime, "PART_DatetimeSelectedDate").Text);
        datetime.Confirm();
        Assert.Null(datetime.Value);

        // The next pick starts a new list.
        Click(scene, Day(datetime, 22));
        datetime.Confirm();
        Assert.Equal(["2023-06-22"], datetime.Value!.Value.Values.Select(v => v[..10]));
    });

    /// <summary>A wheel always shows something: today, as with no value from the start, which Done then writes.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimePresentation.Date, false)]
    [InlineData(DatetimePresentation.Date, true)]
    [InlineData(DatetimePresentation.DateTime, true)]
    [InlineData(DatetimePresentation.Time, false)]
    [InlineData(DatetimePresentation.Time, true)]
    [InlineData(DatetimePresentation.MonthYear, true)]
    public void Null_Turns_A_Wheel_Back_To_Today(DatetimePresentation presentation, bool buttons) => Run((scene, clock) =>
    {
        AvonicDatetime Wheel(string? value) => Show(scene, clock, new AvonicDatetime
        {
            Presentation = presentation, PreferWheel = true, ShowDefaultButtons = buttons, Value = value,
        });

        var today = Wheels(Wheel(null));
        var datetime = Wheel(March10);
        Assert.NotEqual(today, Wheels(datetime));
        var changes = Changes(datetime);
        datetime.Value = null;
        Settle(clock, 800);
        Assert.Equal(today, Wheels(datetime));
        Assert.Null(datetime.Value);
        Assert.Empty(changes);
        datetime.Confirm();
        Assert.Equal("2023-06-20T10:00:00", datetime.Value.ToString());
    });

    /// <summary>With nothing selected the month is the closest to today that <c>min</c> and <c>max</c> allow.</summary>
    [AvaloniaFact]
    public void Null_Shows_The_Month_Closest_To_Today_Within_Max() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-03-10", Max = "2023-05-04" });
        datetime.Value = null;
        Settle(clock, 800);
        Assert.Equal("May 2023", MonthShown(datetime));
        Assert.Empty(ActiveDays(datetime));
    });

    [AvaloniaFact]
    public void A_Value_Cleared_Before_The_Datetime_Is_Shown_Selects_Nothing() => Run((scene, clock) =>
    {
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10 };
        datetime.Value = null;
        Show(scene, clock, datetime);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
    });

    /// <summary>
    /// The time goes back with the date, in the time popover's wheels too: an hour of the morning among the morning's hours, where
    /// Ionic makes them from the old value's afternoon. A value in another month as null.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, null, 10)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, null, 10)]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, "2023-06-22T09:30:00", 9)]
    public void The_Time_Wheels_Go_With_The_Value(DatetimeCalendarRendering rendering, string? value, int hour) => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Value = March10, CalendarRendering = rendering });
        datetime.Value = value;
        Settle(clock, 800);
        Click(scene, Part<Button>(datetime, "PART_TimeButton"));
        Settle(clock, 800);
        var hours = datetime.TimeWheel!.Items.OfType<AvonicPickerColumn>().First();
        Assert.Equal(hour, hours.Value);
        Assert.Equal(Enumerable.Range(0, 12), hours.Items.OfType<AvonicPickerColumnOption>().Select(o => (int)o.Value!).Order());
    });

    /// <summary>Nothing selected already, by <c>reset()</c>, and another month browsed to: the app's null still shows today's.</summary>
    [AvaloniaFact]
    public void Null_With_Nothing_Selected_Shows_Todays_Month() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15" });
        Browsed(() => datetime.Value = null);

        // And an empty list, once the datetime has written its own null.
        datetime.Value = "2023-06-15";
        datetime.Reset();
        datetime.Confirm();
        Assert.Null(datetime.Value);
        Browsed(() => datetime.Value = Array.Empty<string>());

        void Browsed(Action clear)
        {
            datetime.Reset();
            Click(scene, Part<AvonicButton>(datetime, "PART_NextButton"));
            Settle(clock, 800);
            Assert.Equal("July 2023", MonthShown(datetime));
            clear();
            Settle(clock, 800);
            Assert.Equal("June 2023", MonthShown(datetime));
        }
    });

    // ── In an overlay, and with its button ───────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void Null_Clears_A_Datetime_In_An_Overlay_Open_Or_Closed(bool modal, bool open) => Run((scene, clock) =>
    {
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10, ShowDefaultButtons = true };
        AvonicOverlay overlay = modal ? new AvonicModal { Content = datetime, KeepContentsMounted = true } : new AvonicPopover { Content = datetime, KeepContentsMounted = true };
        scene.Window.Content = new StackPanel { Children = { overlay } };
        Present();
        if (open)
        {
            Click(scene, Day(datetime, 22));
        }
        else
        {
            _ = overlay.Dismiss();
            Settle(clock, 600);
        }

        datetime.Value = null;
        Settle(clock, 800);
        if (!open)
        {
            Present();
        }

        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
        Click(scene, Part<AvonicButton>(datetime, "PART_ConfirmButton"));
        Settle(clock, 600);
        Assert.Null(datetime.Value);

        void Present()
        {
            _ = overlay is AvonicPopover popover ? popover.Present(scene.Window) : overlay.Present();
            Settle(clock, 600);
        }
    });

    /// <summary>A modal that takes the datetime from the page and gives it back at each present and dismiss, with a context it inherits.</summary>
    [AvaloniaFact]
    public void A_Bound_Value_In_A_Modal_Is_Shown_At_Each_Present() => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 3, 10));
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, ShowDefaultButtons = true };
        datetime.Bind(AvonicDatetime.ValueProperty, new Binding(nameof(model.When)) { Mode = BindingMode.TwoWay });
        var modal = new AvonicModal { Content = datetime };
        scene.Window.Content = new StackPanel { DataContext = model, Children = { modal } };
        for (var i = 0; i < 2; i++)
        {
            _ = modal.Present();
            Settle(clock, 32);
            Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
            Settle(clock, 800);
            Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
            _ = modal.Dismiss();
            Settle(clock, 600);
        }

        Assert.Equal(new DateTime(2023, 3, 10), model.When);
    });

    /// <summary>Out of the window between presents, as its modal is, it goes to today's month at once, not in front of the user at the next.</summary>
    [AvaloniaFact]
    public void Null_Before_A_Present_Is_Shown_From_Its_Start() => Run((scene, clock) =>
    {
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10 };
        var modal = new AvonicModal { Content = datetime };
        scene.Window.Content = new StackPanel { Children = { modal } };
        _ = modal.Present();
        Settle(clock, 800);
        _ = modal.Dismiss();
        Settle(clock, 600);
        datetime.Value = null;
        Assert.Equal(6, datetime.WorkingParts.Month);
        _ = modal.Present();
        Settle(clock, 32);
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Empty(ActiveDays(datetime));
    });

    [AvaloniaFact]
    public void The_Datetime_Button_Shows_Today_Once_The_Value_Is_Null() => Run((scene, clock) =>
    {
        var (button, datetime) = AvonicDatetimeButtonTests.Stage(scene, clock, new AvonicDatetime { Value = March10 });
        Assert.Equal("Mar 10, 2023", AvonicDatetimeButtonTests.DateButton(button).Text);
        datetime.Value = null;
        Settle(clock, 100);
        Assert.Equal(("Jun 20, 2023", "10:00 AM"), (AvonicDatetimeButtonTests.DateButton(button).Text, AvonicDatetimeButtonTests.TimeButton(button).Text));
    });

    // ── The datetime's own null ──────────────────────────────────────────────────────────────

    /// <summary><c>confirm()</c> with nothing selected in the grid: no value, and the month the user went to stays.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(DatetimeCalendarRendering.SingleGrid)]
    public void Confirm_With_Nothing_Selected_Leaves_The_Month(DatetimeCalendarRendering rendering) => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 6, 15));
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime { ShowDefaultButtons = true, CalendarRendering = rendering }));
        datetime.Reset();
        Click(scene, Part<AvonicButton>(datetime, "PART_NextButton"));
        Settle(clock, 800);
        Assert.Equal("July 2023", MonthShown(datetime));
        datetime.Confirm();
        Assert.Null(model.When);
        Settle(clock, 800);
        Assert.Equal("July 2023", MonthShown(datetime));
    });

    /// <summary>
    /// The last of several dates taken away: no value, in the month it was in, though the model turns the null it's given into an
    /// empty list, which comes back.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Last_Date_Taken_Away_Leaves_The_Month(bool neverNull) => Run((scene, clock) =>
    {
        var model = new Model<List<string>?>(["2023-03-10"], neverNull ? list => list ?? [] : null);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime { Presentation = DatetimePresentation.Date, Multiple = true }));
        var changes = Changes(datetime);
        Click(scene, Day(datetime, 10));
        Settle(clock, 800);
        Assert.Equal(neverNull ? 0 : null, model.When?.Count);
        Assert.Equal(["undefined"], changes);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("March 2023", MonthShown(datetime));
    });

    /// <summary>The same for a day of the next month, whose month the pick goes to: nothing selected there, so today's month.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(DatetimeCalendarRendering.SingleGrid)]
    public void An_Adjacent_Pick_The_Model_Turns_Into_Null_Stays_On_Todays_Month(DatetimeCalendarRendering rendering) => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 6, 15), _ => null);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime
        {
            Presentation = DatetimePresentation.Date, ShowAdjacentDays = true, CalendarRendering = rendering,
        }));
        var month = rendering == DatetimeCalendarRendering.SingleGrid ? datetime.CalendarGrid! : datetime.CalendarMonths!.Months[1];
        Click(scene, month.Days.First(d => d.IsVisible && d.IsAdjacent && d.Parts.Day == 1));
        // Not by way of July.
        Assert.Equal("June 2023", MonthShown(datetime));
        Settle(clock, 800);
        Assert.Null(datetime.Value);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
    });

    /// <summary>Two times of one day of the next month are taken away together, so that they're the last too.</summary>
    [AvaloniaFact]
    public void An_Adjacent_Day_Selected_Twice_Taken_Away_Shows_Its_Month() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime
        {
            Presentation = DatetimePresentation.Date, Multiple = true, ShowAdjacentDays = true, Value = new[] { "2023-04-01T09:00:00", "2023-04-01T17:00:00" },
        });
        Click(scene, Part<AvonicButton>(datetime, "PART_PreviousButton"));
        Settle(clock, 800);
        Click(scene, datetime.CalendarMonths!.Months[1].Days.First(d => d.IsVisible && d.IsAdjacent && d.Parts.Day == 1));
        Settle(clock, 800);
        Assert.Null(datetime.Value);
        Assert.Equal("April 2023", MonthShown(datetime));
    });

    /// <summary>An app that answers a pick with <c>reset()</c>, which leaves the value: it stays unselected, in today's month.</summary>
    [AvaloniaFact]
    public void An_Adjacent_Pick_Reset_By_The_App_Stays_Unselected() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, ShowAdjacentDays = true, Value = "2023-06-15" });
        datetime.IonChange += (_, _) => datetime.Reset();
        Click(scene, datetime.CalendarMonths!.Months[1].Days.First(d => d.IsVisible && d.IsAdjacent && d.Parts.Day == 1));
        Settle(clock, 800);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Equal("2023-07-01", datetime.Value.ToString()![..10]);
    });

    /// <summary>
    /// A selected day of the next month taken away: from a month that isn't today's, to today's if the model answers what's left with
    /// null, and to the day's if it was the last, as the null is then the datetime's own.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, true, "June 2023")]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, false, "April 2023")]
    [InlineData(DatetimeCalendarRendering.SingleGrid, true, "June 2023")]
    [InlineData(DatetimeCalendarRendering.SingleGrid, false, "April 2023")]
    public void An_Adjacent_Date_Taken_Away(DatetimeCalendarRendering rendering, bool others, string month) => Run((scene, clock) =>
    {
        var model = new Model<List<string>?>(others ? ["2023-04-01", "2023-03-10"] : ["2023-04-01"], _ => null);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime
        {
            Presentation = DatetimePresentation.Date, Multiple = true, ShowAdjacentDays = true, CalendarRendering = rendering,
        }));
        if (!others)
        {
            Click(scene, Part<AvonicButton>(datetime, "PART_PreviousButton"));
            Settle(clock, 800);
        }

        Assert.Equal("March 2023", MonthShown(datetime));
        var shown = rendering == DatetimeCalendarRendering.SingleGrid ? datetime.CalendarGrid! : datetime.CalendarMonths!.Months[1];
        Click(scene, shown.Days.First(d => d.IsVisible && d.IsAdjacent && d.Parts.Day == 1));
        Settle(clock, 800);
        Assert.Null(datetime.Value);
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal(month, MonthShown(datetime));
    });

    /// <summary>A model that answers the null with a date, as it's given it: that date is selected, in its month.</summary>
    [AvaloniaFact]
    public void A_Null_The_Model_Turns_Into_A_Date_Selects_It() => Run((scene, clock) =>
    {
        var model = new Model<List<string>?>(["2023-03-10"], list => list ?? ["2023-04-02"]);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime { Presentation = DatetimePresentation.Date, Multiple = true }));
        Click(scene, Day(datetime, 10));
        Settle(clock, 800);
        Assert.Equal("April 2023", MonthShown(datetime));
        Assert.Equal([2], ActiveDays(datetime));
    });

    /// <summary>The Clear button, <c>reset()</c> and then no value: today's month, with one <c>ionChange</c>.</summary>
    [AvaloniaFact]
    public void Clear_Shows_Todays_Month_Once() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10, ShowClearButton = true });
        var changes = Changes(datetime);
        Click(scene, Part<AvonicButton>(datetime, "PART_ClearButton"));
        Settle(clock, 800);
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Empty(ActiveDays(datetime));
        Assert.Equal(["undefined"], changes);
    });

    /// <summary>A model that answers a pick with null, as it's given it: that null is the app's.</summary>
    [AvaloniaFact]
    public void A_Pick_The_Model_Turns_Into_Null_Is_Not_Selected() => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 6, 15), _ => null);
        var datetime = Show(scene, clock, Bound(model, new AvonicDatetime { Presentation = DatetimePresentation.Date }));
        Click(scene, Day(datetime, 22));
        Settle(clock, 100);
        Assert.Null(datetime.Value);
        Assert.Empty(ActiveDays(datetime));
    });

    // ── Null for a moment ────────────────────────────────────────────────────────────────────

    /// <summary>Null and then a value in the month shown, at once or while the calendar scrolls to today's: the value's month stays.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 0)]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 100)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, 0)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, 60)]
    public void Null_And_Then_A_Value_In_The_Month_Shown_Stays_There(DatetimeCalendarRendering rendering, int ms) => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10, CalendarRendering = rendering });
        datetime.Value = null;
        Settle(clock, ms);
        datetime.Value = "2023-03-12";
        Settle(clock, 800);
        Assert.Equal(("March 2023", 12), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
        if (rendering == DatetimeCalendarRendering.ScrolledMonths)
        {
            Assert.Equal(datetime.CalendarBody!.Viewport.Width, datetime.CalendarBody.Offset.X, 1);
            Assert.Equal([2, 3, 4], datetime.CalendarMonths!.Months.Select(m => m.Month));
        }
    });

    /// <summary>Then a value in another month, or null again: the last one's month is the one it ends on.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 0)]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 100)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, 0)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, 60)]
    public void After_Null_The_Last_Value_Decides_The_Month(DatetimeCalendarRendering rendering, int ms) => Run((scene, clock) =>
    {
        Assert.Equal("January 2023", Ends(null, "2023-01-05"));
        Assert.Equal("September 2023", Ends(null, "2023-09-05"));
        Assert.Equal("June 2023", Ends(null, "2023-03-12", null));

        string Ends(params string?[] values)
        {
            var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10, CalendarRendering = rendering });
            foreach (var value in values)
            {
                datetime.Value = value;
                Settle(clock, ms);
            }

            Settle(clock, 800);
            Assert.Equal(values[^1] is null ? 0 : 1, ActiveDays(datetime).Length);
            return MonthShown(datetime);
        }
    });

    /// <summary>The user's own change of month on its way, or resting, as null comes: today's month, not the next one.</summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 100)]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths, 320)]
    [InlineData(DatetimeCalendarRendering.SingleGrid, 60)]
    public void Null_During_The_Users_Change_Of_Month_Shows_Todays(DatetimeCalendarRendering rendering, int ms) => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15", CalendarRendering = rendering });
        Click(scene, Part<AvonicButton>(datetime, "PART_NextButton"));
        Settle(clock, ms);
        Assert.Equal("June 2023", MonthShown(datetime));
        datetime.Value = null;
        Settle(clock, 800);
        Assert.Equal("June 2023", MonthShown(datetime));
        Assert.Empty(ActiveDays(datetime));
    });

    /// <summary>
    /// From dispatcher jobs of different priorities, whose awaits go on in jobs of their own: the wait for a month dropped, ending
    /// late, leaves the next one's month alone.
    /// </summary>
    [AvaloniaFact]
    public void A_Dropped_Months_Wait_Leaves_The_Next_One_Alone() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = March10 });
        Dispatcher.UIThread.Post(() => datetime.Value = null, DispatcherPriority.Background);
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.Post(() =>
        {
            datetime.Value = "2023-03-12";
            datetime.Value = null;
        }, DispatcherPriority.Input);
        Dispatcher.UIThread.RunJobs();
        Settle(clock, 800);
        Assert.Equal("June 2023", MonthShown(datetime));
    });

    /// <summary>A value while the datetime is out of the window, as its month still rests from the user's change: the value's month.</summary>
    [AvaloniaFact]
    public void A_Value_Out_Of_The_Window_Drops_The_Users_Change_Of_Month() => Run((scene, clock) =>
    {
        var datetime = Show(scene, clock, new AvonicDatetime { Presentation = DatetimePresentation.Date, Value = "2023-06-15" });
        var page = (StackPanel)scene.Window.Content!;
        Click(scene, Part<AvonicButton>(datetime, "PART_NextButton"));
        Settle(clock, 320);
        page.Children.Clear();
        datetime.Value = "2023-09-05";
        Settle(clock, 400);
        page.Children.Add(datetime);
        Settle(clock, 400);
        Assert.Equal(("September 2023", 5), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
    });

    // ── A binding that loses its model for a while ───────────────────────────────────────────

    /// <summary>
    /// Out of the page and back, the datetime loses the data context it inherits, so its value, and gets both again: it shows the
    /// value's day and month at once, not a scroll there from today's.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(DatetimeCalendarRendering.ScrolledMonths)]
    [InlineData(DatetimeCalendarRendering.SingleGrid)]
    public void Taken_Out_Of_The_Page_And_Put_Back_It_Shows_Its_Value(DatetimeCalendarRendering rendering) => Run((scene, clock) =>
    {
        var model = new Model<DateTime?>(new DateTime(2023, 3, 10));
        var datetime = new AvonicDatetime { Presentation = DatetimePresentation.Date, CalendarRendering = rendering };
        datetime.Bind(AvonicDatetime.ValueProperty, new Binding(nameof(model.When)) { Mode = BindingMode.TwoWay });
        var page = new StackPanel { DataContext = model, Children = { datetime } };
        scene.Window.Content = page;
        Settle(clock, 400);
        Assert.Equal("March 2023", MonthShown(datetime));

        page.Children.Clear();
        Assert.Null(datetime.Value);
        Settle(clock, 400);
        Assert.Equal(6, datetime.WorkingParts.Month);
        page.Children.Add(datetime);
        Settle(clock, 16);
        Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
        Assert.Equal(new DateTime(2023, 3, 10), model.When);
        Settle(clock, 800);
        Assert.Equal(("March 2023", 10), (MonthShown(datetime), Assert.Single(ActiveDays(datetime))));
    });
}
