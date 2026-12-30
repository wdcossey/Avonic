using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Logging;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-datetime</c>: a calendar grid, or wheels, to pick a date, a time, a month or a year. See
/// <c>docs/components/ion-datetime/README.md</c>. The look is in the theme; the parts are made and kept up to date in code, as
/// Ionic's <c>render()</c> makes them.
/// </summary>
[TemplatePart("PART_DatetimeHeader", typeof(Control))]
[TemplatePart("PART_DatetimeTitle", typeof(Control))]
[TemplatePart("PART_DatetimeSelectedDate", typeof(TextBlock))]
[TemplatePart("PART_CalendarHeader", typeof(Control))]
[TemplatePart("PART_MonthYearButton", typeof(Button))]
[TemplatePart("PART_MonthYearText", typeof(TextBlock))]
[TemplatePart("PART_PreviousButton", typeof(AvonicButton))]
[TemplatePart("PART_NextButton", typeof(AvonicButton))]
[TemplatePart("PART_CalendarDaysOfWeek", typeof(Panel))]
[TemplatePart("PART_CalendarBody", typeof(ScrollViewer))]
[TemplatePart("PART_CalendarMonths", typeof(DatetimeCalendarBodyPanel))]
[TemplatePart("PART_CalendarGrid", typeof(DatetimeCalendarMonth))]
[TemplatePart("PART_MonthYearWheel", typeof(AvonicPicker))]
[TemplatePart("PART_TimeButton", typeof(Button))]
[TemplatePart("PART_TimeText", typeof(TextBlock))]
[TemplatePart("PART_TimePopover", typeof(AvonicPopover))]
[TemplatePart("PART_TimeWheel", typeof(AvonicPicker))]
[TemplatePart("PART_Wheel", typeof(AvonicPicker))]
[TemplatePart("PART_CancelButton", typeof(AvonicButton))]
[TemplatePart("PART_ClearButton", typeof(AvonicButton))]
[TemplatePart("PART_ConfirmButton", typeof(AvonicButton))]
[PseudoClasses(":presentation-date", ":presentation-date-time", ":presentation-time-date", ":presentation-time")]
[PseudoClasses(":presentation-month", ":presentation-month-year", ":presentation-year", ":size-fixed", ":size-cover")]
[PseudoClasses(":prefer-wheel", ":grid", ":show-month-and-year", ":month-year-picker-open", ":readonly", ":ion-color")]
[PseudoClasses(":has-header", ":has-selected-date", ":has-time", ":has-wheel", ":has-footer", ":has-default-buttons")]
[PseudoClasses(":has-clear-button", ":has-buttons", ":has-time-label", ":wheel-in-time", ":calendar-single-grid")]
public partial class AvonicDatetime : TemplatedControl, IItemControl
{
    /// <summary>Ionic's <c>CANCEL_ROLE</c>, the parent overlay's dismiss role for <see cref="Cancel"/>.</summary>
    public const string CancelRole = "datetime-cancel";

    /// <summary>Ionic's <c>CONFIRM_ROLE</c>, the parent overlay's dismiss role for <see cref="Confirm"/>.</summary>
    public const string ConfirmRole = "datetime-confirm";

    /// <summary>The style class of each wheel the datetime makes, Ionic's <c>part="wheel"</c>.</summary>
    public const string WheelClass = "wheel";

    /// <summary>The style class of each wheel's option, Ionic's <c>part="wheel-item"</c>.</summary>
    public const string WheelItemClass = "wheel-item";

    /// <summary>The style class of the working value's option, Ionic's <c>part="wheel-item active"</c>.</summary>
    public const string ActiveClass = "active";

    /// <summary>The style class of the previous and next buttons, Ionic's <c>part="navigation-button"</c>.</summary>
    public const string NavigationButtonClass = "navigation-button";

    /// <summary>The title's <c>text-transform: uppercase</c>, for a string; other content as it is.</summary>
    public static readonly Avalonia.Data.Converters.IValueConverter UppercaseText =
        new Avalonia.Data.Converters.FuncValueConverter<object?, object?>(value => value is string text ? text.ToUpperInvariant() : value);

    /// <summary>Ionic's <c>getToday()</c>: the clock. Tests pin it.</summary>
    internal static Func<DateTime> Now { get; set; } = () => DateTime.Now;

    /// <summary>The scroll's rest before the month changes: Ionic's <c>setTimeout(updateActiveMonth, 50)</c>.</summary>
    internal static readonly TimeSpan ScrollRest = TimeSpan.FromMilliseconds(50);

    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>value</c>. Null is no value. Two-way by default, as the user changes it.</summary>
    public static readonly StyledProperty<DatetimeValue?> ValueProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValue?>(nameof(Value), defaultBindingMode: BindingMode.TwoWay,
            enableDataValidation: true);

    /// <summary>Defines the <see cref="CancelText"/> property.</summary>
    public static readonly StyledProperty<string> CancelTextProperty =
        AvaloniaProperty.Register<AvonicDatetime, string>(nameof(CancelText), "Cancel");

    /// <summary>Defines the <see cref="ClearText"/> property.</summary>
    public static readonly StyledProperty<string> ClearTextProperty =
        AvaloniaProperty.Register<AvonicDatetime, string>(nameof(ClearText), "Clear");

    /// <summary>Defines the <see cref="DoneText"/> property.</summary>
    public static readonly StyledProperty<string> DoneTextProperty =
        AvaloniaProperty.Register<AvonicDatetime, string>(nameof(DoneText), "Done");

    /// <summary>Ionic <c>color</c>: the selected day, today, the header, the wheels and the buttons.</summary>
    public static readonly StyledProperty<string?> ColorProperty = ColorPalette.ColorProperty.AddOwner<AvonicDatetime>();

    /// <summary>Defines the <see cref="DayValues"/> property.</summary>
    public static readonly StyledProperty<DatetimeValueList?> DayValuesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValueList?>(nameof(DayValues));

    /// <summary>Defines the <see cref="MonthValues"/> property.</summary>
    public static readonly StyledProperty<DatetimeValueList?> MonthValuesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValueList?>(nameof(MonthValues));

    /// <summary>Defines the <see cref="YearValues"/> property.</summary>
    public static readonly StyledProperty<DatetimeValueList?> YearValuesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValueList?>(nameof(YearValues));

    /// <summary>Defines the <see cref="HourValues"/> property.</summary>
    public static readonly StyledProperty<DatetimeValueList?> HourValuesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValueList?>(nameof(HourValues));

    /// <summary>Defines the <see cref="MinuteValues"/> property.</summary>
    public static readonly StyledProperty<DatetimeValueList?> MinuteValuesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValueList?>(nameof(MinuteValues));

    /// <summary>Ionic <c>firstDayOfWeek</c>: 0 is Sunday. Read <c>% 7</c>.</summary>
    public static readonly StyledProperty<int> FirstDayOfWeekProperty =
        AvaloniaProperty.Register<AvonicDatetime, int>(nameof(FirstDayOfWeek));

    /// <summary>Defines the <see cref="FormatOptions"/> property.</summary>
    public static readonly StyledProperty<DatetimeFormatOptions?> FormatOptionsProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeFormatOptions?>(nameof(FormatOptions));

    /// <summary>Defines the <see cref="HighlightedDates"/> property.</summary>
    public static readonly StyledProperty<DatetimeHighlightedDates?> HighlightedDatesProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeHighlightedDates?>(nameof(HighlightedDates));

    /// <summary>Ionic <c>hourCycle</c>. Null is the locale's.</summary>
    public static readonly StyledProperty<DatetimeHourCycle?> HourCycleProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeHourCycle?>(nameof(HourCycle));

    /// <summary>Defines the <see cref="IsDateEnabled"/> property.</summary>
    public static readonly StyledProperty<Func<string, bool>?> IsDateEnabledProperty =
        AvaloniaProperty.Register<AvonicDatetime, Func<string, bool>?>(nameof(IsDateEnabled));

    /// <summary>Ionic <c>locale</c>: a culture name; <c>"default"</c> is the current culture.</summary>
    public static readonly StyledProperty<string> LocaleProperty =
        AvaloniaProperty.Register<AvonicDatetime, string>(nameof(Locale), "default");

    /// <summary>Defines the <see cref="Max"/> property.</summary>
    public static readonly StyledProperty<DatetimeValue?> MaxProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValue?>(nameof(Max));

    /// <summary>Defines the <see cref="Min"/> property.</summary>
    public static readonly StyledProperty<DatetimeValue?> MinProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeValue?>(nameof(Min));

    /// <summary>Defines the <see cref="Multiple"/> property.</summary>
    public static readonly StyledProperty<bool> MultipleProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(Multiple));

    /// <summary>Defines the <see cref="PreferWheel"/> property.</summary>
    public static readonly StyledProperty<bool> PreferWheelProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(PreferWheel));

    /// <summary>Defines the <see cref="Presentation"/> property.</summary>
    public static readonly StyledProperty<DatetimePresentation> PresentationProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimePresentation>(nameof(Presentation), DatetimePresentation.DateTime);

    /// <summary>Defines the <see cref="Readonly"/> property.</summary>
    public static readonly StyledProperty<bool> ReadonlyProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(Readonly));

    /// <summary>Defines the <see cref="ShowAdjacentDays"/> property.</summary>
    public static readonly StyledProperty<bool> ShowAdjacentDaysProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(ShowAdjacentDays));

    /// <summary>Defines the <see cref="ShowClearButton"/> property.</summary>
    public static readonly StyledProperty<bool> ShowClearButtonProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(ShowClearButton));

    /// <summary>Defines the <see cref="ShowDefaultButtons"/> property.</summary>
    public static readonly StyledProperty<bool> ShowDefaultButtonsProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(ShowDefaultButtons));

    /// <summary>Defines the <see cref="ShowDefaultTimeLabel"/> property.</summary>
    public static readonly StyledProperty<bool> ShowDefaultTimeLabelProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(ShowDefaultTimeLabel), true);

    /// <summary>Defines the <see cref="ShowDefaultTitle"/> property.</summary>
    public static readonly StyledProperty<bool> ShowDefaultTitleProperty =
        AvaloniaProperty.Register<AvonicDatetime, bool>(nameof(ShowDefaultTitle));

    /// <summary>Defines the <see cref="Size"/> property.</summary>
    public static readonly StyledProperty<DatetimeSize> SizeProperty =
        AvaloniaProperty.Register<AvonicDatetime, DatetimeSize>(nameof(Size), DatetimeSize.Fixed);

    /// <summary>Defines the <see cref="TitleSelectedDatesFormatter"/> property.</summary>
    public static readonly StyledProperty<Func<IReadOnlyList<string>, string>?> TitleSelectedDatesFormatterProperty =
        AvaloniaProperty.Register<AvonicDatetime, Func<IReadOnlyList<string>, string>?>(nameof(TitleSelectedDatesFormatter));

    /// <summary>Ionic's <c>title</c> slot. Its default is <c>"Select Date"</c>.</summary>
    public static readonly StyledProperty<object?> TitleContentProperty =
        AvaloniaProperty.Register<AvonicDatetime, object?>(nameof(TitleContent));

    /// <summary>Defines the <see cref="TitleContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> TitleContentTemplateProperty =
        AvaloniaProperty.Register<AvonicDatetime, IDataTemplate?>(nameof(TitleContentTemplate));

    /// <summary>Ionic's <c>time-label</c> slot. Its default is <c>"Time"</c>.</summary>
    public static readonly StyledProperty<object?> TimeLabelContentProperty =
        AvaloniaProperty.Register<AvonicDatetime, object?>(nameof(TimeLabelContent));

    /// <summary>Defines the <see cref="TimeLabelContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> TimeLabelContentTemplateProperty =
        AvaloniaProperty.Register<AvonicDatetime, IDataTemplate?>(nameof(TimeLabelContentTemplate));

    /// <summary>Ionic's <c>buttons</c> slot: in place of the default buttons; a selection then waits for <see cref="Confirm"/>.</summary>
    public static readonly StyledProperty<object?> ButtonsContentProperty =
        AvaloniaProperty.Register<AvonicDatetime, object?>(nameof(ButtonsContent));

    /// <summary>Defines the <see cref="ButtonsContentTemplate"/> property.</summary>
    public static readonly StyledProperty<IDataTemplate?> ButtonsContentTemplateProperty =
        AvaloniaProperty.Register<AvonicDatetime, IDataTemplate?>(nameof(ButtonsContentTemplate));

    /// <summary>The title shown: <see cref="TitleContent"/>, or Ionic's default <c>"Select Date"</c>.</summary>
    public static readonly DirectProperty<AvonicDatetime, object?> ShownTitleProperty =
        AvaloniaProperty.RegisterDirect<AvonicDatetime, object?>(nameof(ShownTitle), o => o.ShownTitle);

    /// <summary>The time label shown: <see cref="TimeLabelContent"/>, or Ionic's default <c>"Time"</c>.</summary>
    public static readonly DirectProperty<AvonicDatetime, object?> ShownTimeLabelProperty =
        AvaloniaProperty.RegisterDirect<AvonicDatetime, object?>(nameof(ShownTimeLabel), o => o.ShownTimeLabel);

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Defines the <see cref="IonChange"/> event.</summary>
    public static readonly RoutedEvent<DatetimeChangeEventArgs> IonChangeEvent =
        RoutedEvent.Register<AvonicDatetime, DatetimeChangeEventArgs>(nameof(IonChange), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="IonCancel"/> event.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonCancelEvent =
        RoutedEvent.Register<AvonicDatetime, RoutedEventArgs>(nameof(IonCancel), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="IonFocus"/> event.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonFocusEvent =
        RoutedEvent.Register<AvonicDatetime, RoutedEventArgs>(nameof(IonFocus), RoutingStrategies.Bubble);

    /// <summary>Defines the <see cref="IonBlur"/> event.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonBlurEvent =
        RoutedEvent.Register<AvonicDatetime, RoutedEventArgs>(nameof(IonBlur), RoutingStrategies.Bubble);

    static AvonicDatetime()
    {
        ValidationErrors.Follow<AvonicDatetime>(datetime => datetime.UpdateHint());

        FocusableProperty.OverrideDefaultValue<AvonicDatetime>(false);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicDatetime"/> class.</summary>
    public AvonicDatetime()
    {
        // Ionic stops its inner components' ionFocus and ionBlur at the datetime, so that an app hears only the datetime's.
        AddHandler(AvonicButton.IonFocusEvent, (_, e) => e.Handled = true);
        AddHandler(AvonicButton.IonBlurEvent, (_, e) => e.Handled = true);

        // CalendarRendering's default, read once here, as a prop's default from the config is. At style priority, and before any
        // style, so that an app's value, set or in a style, wins.
        if (AvonicConfig.DatetimeCalendarRendering != DatetimeCalendarRendering.ScrolledMonths)
        {
            SetValue(CalendarRenderingProperty, AvonicConfig.DatetimeCalendarRendering, BindingPriority.Style);
        }
    }

    /// <summary>
    /// The value of the datetime as a valid ISO 8601 datetime string. This should be a list of strings only when
    /// <see cref="Multiple"/> is <see langword="true"/>.
    /// </summary>
    /// <remarks>
    /// Null is no value: set by the app, it clears the selection, as <see cref="Reset"/> does. Two-way by default, as the user
    /// changes it. A zone (<c>Z</c>, <c>+05:30</c>) is read and dropped: the wall clock as written is the value, and what the
    /// datetime writes has no zone. A view model's <see cref="DateTime"/>,
    /// <see cref="DateOnly"/> or <see cref="TimeOnly"/> binds too, by its digits: what the user picks is of the
    /// <see cref="DateTimeKind.Unspecified"/> kind, with no seconds. A <see cref="DateTimeOffset"/> doesn't.
    /// </remarks>
    public DatetimeValue? Value
    {
        get => GetValue(ValueProperty)?.WithoutSource();
        set => SetValue(ValueProperty, value);
    }

    /// <summary>The text to display on the picker's cancel button.</summary>
    public string CancelText { get => GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }

    /// <summary>The text to display on the picker's "Clear" button.</summary>
    public string ClearText { get => GetValue(ClearTextProperty); set => SetValue(ClearTextProperty, value); }

    /// <summary>The text to display on the picker's "Done" button.</summary>
    public string DoneText { get => GetValue(DoneTextProperty); set => SetValue(DoneTextProperty, value); }

    /// <summary>
    /// The color to use from your application's color palette. Default options are: <c>"primary"</c>, <c>"secondary"</c>,
    /// <c>"tertiary"</c>, <c>"success"</c>, <c>"warning"</c>, <c>"danger"</c>, <c>"light"</c>, <c>"medium"</c>, and
    /// <c>"dark"</c>. For more information on colors, refer to
    /// <see href="https://ionicframework.com/docs/theming/basics">theming</see>.
    /// </summary>
    public string? Color { get => GetValue(ColorProperty); set => SetValue(ColorProperty, value); }

    /// <summary>
    /// Values used to create the list of selectable days. By default every day is shown for the given month. However, to
    /// control exactly which days of the month to display, the <see cref="DayValues"/> input can take a number, an array of
    /// numbers, or a string of comma separated numbers. Note that even if the array days have an invalid number for the
    /// selected month, like <c>31</c> in February, it will correctly not show days which are not valid for the selected month.
    /// </summary>
    public DatetimeValueList? DayValues { get => GetValue(DayValuesProperty); set => SetValue(DayValuesProperty, value); }

    /// <summary>
    /// Values used to create the list of selectable months. By default the month values range from <c>1</c> to <c>12</c>.
    /// However, to control exactly which months to display, the <see cref="MonthValues"/> input can take a number, an array of
    /// numbers, or a string of comma separated numbers. For example, if only summer months should be shown, then this input
    /// value would be <c>MonthValues="6,7,8"</c>. Note that month numbers do not have a zero-based index, meaning January's
    /// value is <c>1</c>, and December's is <c>12</c>.
    /// </summary>
    public DatetimeValueList? MonthValues { get => GetValue(MonthValuesProperty); set => SetValue(MonthValuesProperty, value); }

    /// <summary>
    /// Values used to create the list of selectable years. By default the year values range between the <see cref="Min"/> and
    /// <see cref="Max"/> datetime inputs. However, to control exactly which years to display, the <see cref="YearValues"/>
    /// input can take a number, an array of numbers, or a string of comma separated numbers. For example, to show upcoming and
    /// recent leap years, this input's value would be <c>YearValues="2008,2012,2016,2020,2024"</c>.
    /// </summary>
    public DatetimeValueList? YearValues { get => GetValue(YearValuesProperty); set => SetValue(YearValuesProperty, value); }

    /// <summary>
    /// Values used to create the list of selectable hours. By default the hour values range from <c>0</c> to <c>23</c> for
    /// 24-hour, or <c>1</c> to <c>12</c> for 12-hour. However, to control exactly which hours to display, the
    /// <see cref="HourValues"/> input can take a number, an array of numbers, or a string of comma separated numbers.
    /// </summary>
    public DatetimeValueList? HourValues { get => GetValue(HourValuesProperty); set => SetValue(HourValuesProperty, value); }

    /// <summary>
    /// Values used to create the list of selectable minutes. By default the minutes range from <c>0</c> to <c>59</c>. However,
    /// to control exactly which minutes to display, the <see cref="MinuteValues"/> input can take a number, an array of
    /// numbers, or a string of comma separated numbers. For example, if the minute selections should only be every 15 minutes,
    /// then this input value would be <c>MinuteValues="0,15,30,45"</c>.
    /// </summary>
    public DatetimeValueList? MinuteValues { get => GetValue(MinuteValuesProperty); set => SetValue(MinuteValuesProperty, value); }

    /// <summary>
    /// The first day of the week to use for <see cref="AvonicDatetime"/>. The default value is <c>0</c> and represents Sunday.
    /// </summary>
    /// <remarks>
    /// Read modulo 7: a negative value counts back from Sunday, where Ionic's grid breaks.
    /// </remarks>
    public int FirstDayOfWeek { get => GetValue(FirstDayOfWeekProperty); set => SetValue(FirstDayOfWeekProperty, value); }

    /// <summary>
    /// Formatting options for dates and times. Should include a <see cref="DatetimeFormatOptions.Date"/> and/or
    /// <see cref="DatetimeFormatOptions.Time"/> object, each of which is of type <see cref="DateTimeFormatOptions"/>, Avonic's
    /// <see href="https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Global_Objects/Intl/DateTimeFormat/DateTimeFormat#options">Intl.DateTimeFormatOptions</see>.
    /// </summary>
    /// <remarks>
    /// Written by .NET's <see cref="CultureInfo"/>, not by Intl, as near as its patterns allow.
    /// <see cref="DateTimeFormatOptions.TimeZone"/> and <see cref="DateTimeFormatOptions.TimeZoneName"/> are warned about and
    /// ignored, as Ionic's.
    /// </remarks>
    public DatetimeFormatOptions? FormatOptions { get => GetValue(FormatOptionsProperty); set => SetValue(FormatOptionsProperty, value); }

    /// <summary>
    /// <para>
    /// Used to apply custom text and background colors to specific dates.
    /// </para>
    /// <para>
    /// Can be either an array of objects containing ISO strings and colors, or a callback that receives an ISO string and
    /// returns the colors.
    /// </para>
    /// <para>
    /// Only applies to the <see cref="DatetimePresentation.Date"/>, <see cref="DatetimePresentation.DateTime"/>, and
    /// <see cref="DatetimePresentation.TimeDate"/> presentations, with <see cref="PreferWheel"/> <see langword="false"/>.
    /// </para>
    /// </summary>
    /// <remarks>
    /// The colours and the border are CSS text (<see cref="DatetimeHighlightStyle"/>); one Avalonia can't read is ignored.
    /// </remarks>
    public DatetimeHighlightedDates? HighlightedDates { get => GetValue(HighlightedDatesProperty); set => SetValue(HighlightedDatesProperty, value); }

    /// <summary>
    /// The hour cycle of the <see cref="AvonicDatetime"/>. If no value is set, this is specified by the current locale.
    /// </summary>
    public DatetimeHourCycle? HourCycle { get => GetValue(HourCycleProperty); set => SetValue(HourCycleProperty, value); }

    /// <summary>
    /// <para>
    /// Returns if an individual date (calendar day) is enabled or disabled.
    /// </para>
    /// <para>
    /// If <see langword="true"/>, the day will be enabled/interactive. If <see langword="false"/>, the day will be
    /// disabled/non-interactive.
    /// </para>
    /// <para>
    /// The function accepts an ISO 8601 date string of a given day. By default, all days are enabled. Developers can use this
    /// function to write custom logic to disable certain days.
    /// </para>
    /// <para>
    /// The function is called for each rendered calendar day, for the previous, current and next month. Custom implementations
    /// should be optimized for performance to avoid jank.
    /// </para>
    /// </summary>
    /// <remarks>
    /// The function is given a date such as <c>"2023-06-15"</c>. The scrolled calendar makes the months either side of the one
    /// shown a few frames after it's drawn, so it's called for their days then, not at the first draw.
    /// </remarks>
    public Func<string, bool>? IsDateEnabled { get => GetValue(IsDateEnabledProperty); set => SetValue(IsDateEnabledProperty, value); }

    /// <summary>
    /// The locale to use for <see cref="AvonicDatetime"/>. This impacts month and day name formatting. The <c>"default"</c>
    /// value refers to the default locale set by your device.
    /// </summary>
    /// <remarks>
    /// A .NET culture name, such as <c>"ja-JP"</c>; <c>"default"</c> is <see cref="CultureInfo.CurrentCulture"/>.
    /// The text is .NET's <see cref="CultureInfo"/>, where Ionic's is the browser's <c>Intl</c>: see
    /// <c>docs/components/ion-datetime/README.md</c> for where they differ.
    /// </remarks>
    public string Locale { get => GetValue(LocaleProperty); set => SetValue(LocaleProperty, value); }

    /// <summary>
    /// The maximum datetime allowed. Value must be a date string following the
    /// <see href="https://www.w3.org/TR/NOTE-datetime">ISO 8601 datetime format standard</see>, such as <c>1996-12-19</c>. The
    /// format does not have to be specific to an exact datetime. For example, the maximum could just be the year, such as
    /// <c>1994</c>. Defaults to the end of this year.
    /// </summary>
    /// <remarks>
    /// A <see cref="DateTime"/> or a <see cref="DateOnly"/> too. A day alone ends at its last minute, and a <see cref="DateTime"/> at its
    /// time: one at midnight leaves only 0:00 of its day. A time alone is December 31 of this year at that time, as Ionic reads it, not a
    /// limit for every day.
    /// </remarks>
    public DatetimeValue? Max { get => GetValue(MaxProperty); set => SetValue(MaxProperty, value); }

    /// <summary>
    /// The minimum datetime allowed. Value must be a date string following the
    /// <see href="https://www.w3.org/TR/NOTE-datetime">ISO 8601 datetime format standard</see>, such as <c>1996-12-19</c>. The
    /// format does not have to be specific to an exact datetime. For example, the minimum could just be the year, such as
    /// <c>1994</c>. Defaults to the beginning of the year, 100 years ago from today.
    /// </summary>
    /// <remarks>
    /// A <see cref="DateTime"/> or a <see cref="DateOnly"/> too. A time alone is January 1 of this year at that time, as Ionic reads it,
    /// not a limit for every day.
    /// </remarks>
    public DatetimeValue? Min { get => GetValue(MinProperty); set => SetValue(MinProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, multiple dates can be selected at once. Only applies to <see cref="Presentation"/>
    /// <see cref="DatetimePresentation.Date"/> and <see cref="PreferWheel"/> <see langword="false"/>.
    /// </summary>
    public bool Multiple { get => GetValue(MultipleProperty); set => SetValue(MultipleProperty, value); }

    /// <summary>
    /// <para>
    /// If <see langword="true"/>, a wheel picker will be rendered instead of a calendar grid where possible. If
    /// <see langword="false"/>, a calendar grid will be rendered instead of a wheel picker where possible.
    /// </para>
    /// <para>
    /// A wheel picker can be rendered instead of a grid when <see cref="Presentation"/> is one of the following values:
    /// <see cref="DatetimePresentation.Date"/>, <see cref="DatetimePresentation.DateTime"/>, or
    /// <see cref="DatetimePresentation.TimeDate"/>.
    /// </para>
    /// <para>
    /// A wheel picker will always be rendered regardless of the <see cref="PreferWheel"/> value when <see cref="Presentation"/>
    /// is one of the following values: <see cref="DatetimePresentation.Time"/>, <see cref="DatetimePresentation.Month"/>,
    /// <see cref="DatetimePresentation.MonthYear"/>, or <see cref="DatetimePresentation.Year"/>.
    /// </para>
    /// </summary>
    public bool PreferWheel { get => GetValue(PreferWheelProperty); set => SetValue(PreferWheelProperty, value); }

    /// <summary>
    /// Which values you want to select. <see cref="DatetimePresentation.Date"/> will show a calendar picker to select the
    /// month, day, and year. <see cref="DatetimePresentation.Time"/> will show a time picker to select the hour, minute, and
    /// (optionally) AM/PM. <see cref="DatetimePresentation.DateTime"/> will show the date picker first and time picker second.
    /// <see cref="DatetimePresentation.TimeDate"/> will show the time picker first and date picker second.
    /// </summary>
    public DatetimePresentation Presentation { get => GetValue(PresentationProperty); set => SetValue(PresentationProperty, value); }

    /// <summary>If <see langword="true"/>, the datetime appears normal but the selected date cannot be changed.</summary>
    public bool Readonly { get => GetValue(ReadonlyProperty); set => SetValue(ReadonlyProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, the datetime calendar displays a six-week (42-day) layout, including days from the previous
    /// and next months to fill the grid. These adjacent days are selectable unless disabled.
    /// </summary>
    public bool ShowAdjacentDays { get => GetValue(ShowAdjacentDaysProperty); set => SetValue(ShowAdjacentDaysProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, a "Clear" button will be rendered alongside the default "Cancel" and "OK" buttons at the
    /// bottom of the <see cref="AvonicDatetime"/> component. Developers can also use the <see cref="ButtonsContent"/> slot if they
    /// want to customize these buttons. If custom buttons are set in the <see cref="ButtonsContent"/> slot then the default buttons
    /// will not be rendered.
    /// </summary>
    public bool ShowClearButton { get => GetValue(ShowClearButtonProperty); set => SetValue(ShowClearButtonProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, the default "Cancel" and "OK" buttons will be rendered at the bottom of the
    /// <see cref="AvonicDatetime"/> component. Developers can also use the <see cref="ButtonsContent"/> slot if they want to
    /// customize these buttons. If custom buttons are set in the <see cref="ButtonsContent"/> slot then the default buttons will
    /// not be rendered.
    /// </summary>
    public bool ShowDefaultButtons { get => GetValue(ShowDefaultButtonsProperty); set => SetValue(ShowDefaultButtonsProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, the default "Time" label will be rendered for the time selector of the
    /// <see cref="AvonicDatetime"/> component. Developers can also use the <see cref="TimeLabelContent"/> slot if they want to
    /// customize this label. If a custom label is set in the <see cref="TimeLabelContent"/> slot then the default label will
    /// not be rendered.
    /// </summary>
    public bool ShowDefaultTimeLabel { get => GetValue(ShowDefaultTimeLabelProperty); set => SetValue(ShowDefaultTimeLabelProperty, value); }

    /// <summary>
    /// If <see langword="true"/>, a header will be shown above the calendar picker. This will include both the slotted title,
    /// and the selected date.
    /// </summary>
    public bool ShowDefaultTitle { get => GetValue(ShowDefaultTitleProperty); set => SetValue(ShowDefaultTitleProperty, value); }

    /// <summary>
    /// If <see cref="DatetimeSize.Cover"/>, the <see cref="AvonicDatetime"/> will expand to cover the full width of its container.
    /// If <see cref="DatetimeSize.Fixed"/>, the <see cref="AvonicDatetime"/> will have a fixed width.
    /// </summary>
    public DatetimeSize Size { get => GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    /// <summary>
    /// A callback used to format the header text that shows how many dates are selected. Only used if there are 0 or more than
    /// 1 selected (i.e. unused for exactly 1). By default, the header text is set to "numberOfDates days".
    /// </summary>
    public Func<IReadOnlyList<string>, string>? TitleSelectedDatesFormatter
    {
        get => GetValue(TitleSelectedDatesFormatterProperty);
        set => SetValue(TitleSelectedDatesFormatterProperty, value);
    }

    /// <summary>The title of the datetime.</summary>
    /// <remarks>
    /// Shown when <see cref="ShowDefaultTitle"/> is <see langword="true"/>; its default is <c>"Select Date"</c>, upper-cased in md.
    /// </remarks>
    public object? TitleContent { get => GetValue(TitleContentProperty); set => SetValue(TitleContentProperty, value); }

    /// <summary>The data template for <see cref="TitleContent"/>.</summary>
    public IDataTemplate? TitleContentTemplate { get => GetValue(TitleContentTemplateProperty); set => SetValue(TitleContentTemplateProperty, value); }

    /// <summary>The label for the time selector in the datetime.</summary>
    /// <remarks>Its default is <c>"Time"</c>.</remarks>
    public object? TimeLabelContent { get => GetValue(TimeLabelContentProperty); set => SetValue(TimeLabelContentProperty, value); }

    /// <summary>The data template for <see cref="TimeLabelContent"/>.</summary>
    public IDataTemplate? TimeLabelContentTemplate { get => GetValue(TimeLabelContentTemplateProperty); set => SetValue(TimeLabelContentTemplateProperty, value); }

    /// <summary>The buttons in the datetime.</summary>
    /// <remarks>
    /// In place of the default buttons; a selection then waits for <see cref="Confirm"/>, as it does with
    /// <see cref="ShowDefaultButtons"/>.
    /// </remarks>
    public object? ButtonsContent { get => GetValue(ButtonsContentProperty); set => SetValue(ButtonsContentProperty, value); }

    /// <summary>The data template for <see cref="ButtonsContent"/>.</summary>
    public IDataTemplate? ButtonsContentTemplate { get => GetValue(ButtonsContentTemplateProperty); set => SetValue(ButtonsContentTemplateProperty, value); }

    /// <summary>The title shown, for the theme: <see cref="TitleContent"/>, or Ionic's default <c>"Select Date"</c>.</summary>
    public object? ShownTitle => TitleContent ?? "Select Date";

    /// <summary>The time label shown, for the theme: <see cref="TimeLabelContent"/>, or Ionic's default <c>"Time"</c>.</summary>
    public object? ShownTimeLabel => TimeLabelContent ?? "Time";

    /// <summary>
    /// <para>
    /// Emitted when the value (selected date) has changed.
    /// </para>
    /// <para>
    /// This event will not emit when programmatically setting the <see cref="Value"/> property.
    /// </para>
    /// </summary>
    public event EventHandler<DatetimeChangeEventArgs>? IonChange
    {
        add => AddHandler(IonChangeEvent, value);
        remove => RemoveHandler(IonChangeEvent, value);
    }

    /// <summary>Emitted when the datetime selection was cancelled.</summary>
    public event EventHandler<RoutedEventArgs>? IonCancel
    {
        add => AddHandler(IonCancelEvent, value);
        remove => RemoveHandler(IonCancelEvent, value);
    }

    /// <summary>Emitted when the datetime has focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonFocus
    {
        add => AddHandler(IonFocusEvent, value);
        remove => RemoveHandler(IonFocusEvent, value);
    }

    /// <summary>Emitted when the datetime loses focus.</summary>
    public event EventHandler<RoutedEventArgs>? IonBlur
    {
        add => AddHandler(IonBlurEvent, value);
        remove => RemoveHandler(IonBlurEvent, value);
    }

    /// <summary>Ionic's internal <c>ionValueChange</c>, after every change of <see cref="Value"/>, for <c>ion-datetime-button</c>.</summary>
    internal event EventHandler<DatetimeValue?>? ValueChange;

    /// <summary>Ionic's internal <c>ionRender</c>, a frame after the presentation changes, for <c>ion-datetime-button</c>.</summary>
    internal event EventHandler? Rendered;

    ItemControlType IItemControl.ItemControlType => ItemControlType.Datetime;

    void IItemControl.OnItemTap()
    {
    }

    /// <summary>The culture <see cref="Locale"/> names.</summary>
    internal CultureInfo Culture => DatetimeIntl.Culture(Locale);

    /// <summary>The peer's help text: a validation error's, an extension (#379), as Ionic's has no error text.</summary>
    internal string? Hint => _hint;

    /// <summary>A validation error's text.</summary>
    private void UpdateHint() => ValidationErrors.SetHint(this, ref _hint, ValidationErrors.ShownText(this, null));

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new DatetimeAutomationPeer(this);

    private static void Warn(object source, string message) =>
        Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(source, message);
}

/// <summary>The datetime as a group, named by nothing of its own, as Ionic's host has no role.</summary>
internal sealed class DatetimeAutomationPeer(AvonicDatetime owner) : ControlAutomationPeer(owner)
{
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    protected override string? GetHelpTextCore() => ValidationErrors.HelpText(owner, base.GetHelpTextCore(), owner.Hint);

    protected override bool IsContentElementCore() => false;
}
