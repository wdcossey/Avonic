using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// Keeps a text field's caret from scrolling the field into view where Chromium doesn't (#328, #332). Avalonia's text presenter
/// asks to bring its caret into view whenever the caret moves, focused or not: at once while its layout is valid, else posted at
/// <c>AfterRender</c>, after the next layout, as a value written to the field moves the caret to its end. Chromium reveals the
/// caret only for focus and the user's own edits, caret moves and compositions: never in an input that isn't focused, and never
/// for a value or a selection set by a script, focused or not (measured on Ionic 9.0.11, #332).
/// </summary>
/// <remarks>
/// <para>So a request from inside the field, the caret's, is dropped while the field doesn't have keyboard focus, and while its
/// text and caret are still what a value set in code wrote: from <see cref="FromCode"/> until the user's edit, a caret move or a
/// selection changes the field's text, caret or selection, or its presenter's caret, which a key moves first. A key that leaves
/// the caret where it is doesn't count, as in Chromium; a composition does, though it changes neither. Whenever Avalonia raises
/// the request, it's judged by the field's state, not by when it comes.</para>
/// <para>A request for the field itself, <c>BringIntoView()</c> from an app or automation, or a scroller bringing a
/// newly focused field into view, isn't the caret's, and goes on, as <c>scrollIntoView()</c> and focus do.</para>
/// <para>A field it <see cref="Follow"/>s is handled at its text presenter, so that the field's own scroller, the text's, doesn't
/// act on a dropped request either, and Chromium's own scroll is kept (#337): focus by a key or from code brings the caret into
/// view, in the field's own scroller and then in the page's, which shows it in a field taller than the page (#340), as
/// Chromium's <c>focus()</c> reveals it, where Avalonia asks for nothing. Not a selection, which Chromium leaves where it is;
/// not for a click, which puts the caret where it's clicked; nor for the focus a window gives back when it's active again. And a
/// one-line field shows its start once it loses focus, as an <c>&lt;input&gt;</c> does, where a <c>&lt;textarea&gt;</c> keeps
/// its lines.</para>
/// </remarks>
internal sealed class CaretStaysOutOfView
{
    private static readonly ConditionalWeakTable<TextBox, CaretStaysOutOfView> Fields = new();

    private readonly TextBox _field;
    private Control? _at;
    private bool _following;
    private bool _oneLine;
    private bool _writing;
    private bool _fromCode;
    private int _caret;
    private int _epoch;
    private bool _waitingForMenu;
    private bool _lostWithItsWindow;

    private CaretStaysOutOfView(TextBox field)
    {
        _field = field;
        field.PropertyChanged += OnFieldPropertyChanged;
    }

    /// <summary>
    /// Handles <paramref name="field"/>'s caret requests at <paramref name="at"/>: the field, or a part of its template that the
    /// request reaches first, such as its text presenter, so that the field's own scroller doesn't act on it either. Null stops.
    /// </summary>
    public static void Attach(TextBox field, Control? at)
    {
        var helper = Fields.GetValue(field, static field => new CaretStaysOutOfView(field));
        helper._at?.RemoveHandler(Control.RequestBringIntoViewEvent, helper.OnRequestBringIntoView);
        helper._at = at;
        at?.AddHandler(Control.RequestBringIntoViewEvent, helper.OnRequestBringIntoView);
    }

    /// <summary>
    /// Handles <paramref name="field"/>'s caret requests at its template's <c>PART_TextPresenter</c>, or at the field if it has none,
    /// following each new template, and keeps the field's own scroll as Chromium's: the caret brought into view on focus that
    /// isn't a click, in the page too, and, for a <paramref name="oneLine"/> field, its start shown when it loses focus.
    /// </summary>
    public static void Follow(TextBox field, bool oneLine)
    {
        var helper = Fields.GetValue(field, static field => new CaretStaysOutOfView(field));
        helper._oneLine = oneLine;
        if (helper._following)
        {
            return;
        }

        helper._following = true;
        field.TemplateApplied += helper.OnTemplateApplied;
        field.GotFocus += helper.OnGotFocus;
        field.LostFocus += helper.OnLostFocus;
        Attach(field, field.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault(IsFieldsPresenter) ?? (Control)field);

        bool IsFieldsPresenter(TextPresenter presenter) => presenter.Name == "PART_TextPresenter" && presenter.TemplatedParent == field;
    }

    /// <summary>Stops <see cref="Follow"/>ing <paramref name="field"/>, and handling its caret requests.</summary>
    public static void Unfollow(TextBox field)
    {
        if (!Fields.TryGetValue(field, out var helper))
        {
            return;
        }

        if (helper._following)
        {
            helper._following = false;
            field.TemplateApplied -= helper.OnTemplateApplied;
            field.GotFocus -= helper.OnGotFocus;
            field.LostFocus -= helper.OnLostFocus;
        }

        Attach(field, null);
    }

    /// <summary>
    /// Around writing a value set in code to <paramref name="field"/>, its text and caret: the caret this puts there stays out of
    /// view until the user moves it. Not for what a control writes during the user's edit, which Chromium reveals, as the user's
    /// edit reached the native field first.
    /// </summary>
    public static Writing FromCode(TextBox field) => new(Fields.TryGetValue(field, out var helper) ? helper : null);

    private void OnFieldPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (!_writing && (e.Property == TextBox.TextProperty || e.Property == TextBox.CaretIndexProperty
                          || e.Property == TextBox.SelectionStartProperty || e.Property == TextBox.SelectionEndProperty))
        {
            _fromCode = false;
        }
    }

    private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
        Attach(_field, e.NameScope.Find<TextPresenter>("PART_TextPresenter") ?? (Control)_field);

    /// <summary>
    /// Chromium's <c>focus()</c> reveals the caret, in the field's own scroller and in every one around it: from code, by a label
    /// or an item, by Tab. Not a selection, such as Tab's of a one-line field's text, whose start shows, or one kept since the
    /// field last had focus. Not for a click, which puts the caret where it's clicked, nor for the focus a window gives back
    /// when it's active again, which scrolls nothing. After the field's own work on focus (Tab's select-all, and its caret's
    /// request), and after the next layout if the text isn't laid out yet, a value set just before focus or a host that changes
    /// its layout on focus: at <c>Loaded</c>, after the layout and after the caret's request, which Avalonia posts at its
    /// internal <c>AfterRender</c>.
    /// </summary>
    /// <remarks>A posted reveal is for this focus, with its caret: not if the field was focused again, or written from code,
    /// before it runs, as Chromium's reveal came before them.</remarks>
    private void OnGotFocus(object? sender, FocusChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, _field))
        {
            return;
        }

        var epoch = ++_epoch;

        // Avalonia gives the focus back before it says the window is active. A field that lost it with its window is still the
        // document's active element in Chromium, whose focus(), called meanwhile, scrolls nothing either.
        var backWithItsWindow = _lostWithItsWindow && FieldBlur.InactiveWindow(_field) is not null;
        _lostWithItsWindow = false;
        if (e.NavigationMethod == NavigationMethod.Pointer || backWithItsWindow || _at is not TextPresenter presenter)
        {
            return;
        }

        if (presenter.IsMeasureValid && presenter.IsArrangeValid)
        {
            RevealCaret(presenter);
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (epoch == _epoch)
                {
                    RevealCaret(presenter);
                }
            }, DispatcherPriority.Loaded);
        }
    }

    /// <summary>
    /// An <c>&lt;input&gt;</c> that loses focus scrolls its text back to its start; a <c>&lt;textarea&gt;</c> doesn't. Once the
    /// focus has moved, and only if it has left the field: not for something focusable in the field's own template, nor for its
    /// own context menu, which Chromium's doesn't take, and which Avalonia's text box doesn't count as a blur either, keeping its
    /// selection. Then the field's start shows when the menu closes, if the focus doesn't come back.
    /// </summary>
    private void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, _field))
        {
            return;
        }

        var toNothing = e.NewFocusedElement is null;
        Dispatcher.UIThread.Post(() =>
        {
            _lostWithItsWindow = toNothing && !_field.IsFocused
                && FieldBlur.WaitForWindow(_field, () => _lostWithItsWindow = false);
            if (_oneLine)
            {
                ShowStartIfBlurred();
            }
        }, DispatcherPriority.Normal);
    }

    private void ShowStartIfBlurred()
    {
        if (_field.IsKeyboardFocusWithin || _waitingForMenu)
        {
            return;
        }

        if (FieldBlur.WaitForMenu(_field, AfterMenu))
        {
            _waitingForMenu = true;
            return;
        }

        if (OwnScroller() is { } viewer && viewer.Offset.X != 0)
        {
            viewer.SetCurrentValue(ScrollViewer.OffsetProperty, viewer.Offset.WithX(0));
        }
    }

    private void AfterMenu()
    {
        _waitingForMenu = false;
        ShowStartIfBlurred();
    }

    /// <summary>
    /// The caret's box, as the presenter's own request has it, brought into view with the least scroll: in the field's own
    /// scroller, and then in each scroller around the field that brings what's focused in it into view
    /// (<c>ScrollViewer.BringIntoViewOnFocusChange</c>), from the closest. In a field that fits its page, the caret is in view with
    /// it. On the layout as it is now, as Chromium's <c>focus()</c> lays out first, and again after each scroll, which moves the
    /// caret for the next.
    /// </summary>
    private void RevealCaret(TextPresenter presenter)
    {
        if (!ReferenceEquals(_at, presenter) || !_field.IsKeyboardFocusWithin || _field.SelectionStart != _field.SelectionEnd
            || presenter.FindAncestorOfType<ScrollContentPresenter>() is not { } scroller || !_field.IsVisualAncestorOf(scroller))
        {
            return;
        }

        _field.UpdateLayout();
        var caret = presenter.TextLayout.HitTestTextPosition(presenter.CaretIndex).WithWidth(0);
        Scroll(scroller);
        foreach (var viewer in _field.GetVisualAncestors().OfType<ScrollViewer>().ToArray())
        {
            if (viewer.BringIntoViewOnFocusChange
                && _field.GetVisualAncestors().OfType<ScrollContentPresenter>().FirstOrDefault(content => content.TemplatedParent == viewer) is { } page)
            {
                Scroll(page);
            }
        }

        void Scroll(ScrollContentPresenter content)
        {
            if (content.BringDescendantIntoView(presenter, caret))
            {
                _field.UpdateLayout();
            }
        }
    }

    /// <summary>The scroller of the field's text, in its template, if the field is handled at its text presenter.</summary>
    private ScrollViewer? OwnScroller() =>
        _at is TextPresenter presenter && presenter.FindAncestorOfType<ScrollViewer>() is { } viewer && _field.IsVisualAncestorOf(viewer)
            ? viewer
            : null;

    private void OnRequestBringIntoView(object? sender, RequestBringIntoViewEventArgs e)
    {
        if (ReferenceEquals(e.TargetObject, _field))
        {
            return;
        }

        if (!_field.IsKeyboardFocusWithin || IsWhereCodePutIt(e.TargetObject))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// The caret is still where a value set in code put it. Not during a composition, nor once the presenter has moved its caret,
    /// which a key does before the text box copies it. The write's own request comes after it: a new text invalidates the
    /// presenter's layout, so the presenter posts it.
    /// </summary>
    private bool IsWhereCodePutIt(object? target) => _fromCode && target switch
    {
        TextPresenter presenter => presenter.PreeditText is not { Length: > 0 } && presenter.CaretIndex == _caret,
        _ => true,
    };

    /// <summary>The write of <see cref="FromCode"/>, until it's disposed.</summary>
    public readonly struct Writing : IDisposable
    {
        private readonly CaretStaysOutOfView? _helper;

        internal Writing(CaretStaysOutOfView? helper)
        {
            _helper = helper;
            if (helper is not null)
            {
                helper._writing = true;
            }
        }

        public void Dispose()
        {
            if (_helper is not null)
            {
                _helper._writing = false;
                _helper._epoch++;
                _helper._fromCode = true;
                _helper._caret = _helper._field.CaretIndex;
            }
        }
    }
}
