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
/// act on a dropped request either, and Chromium's own scroll is kept (#337): focus by a key or from code brings the selection,
/// or the caret, into view in the field's own scroller only, as Chromium's <c>focus()</c> reveals it, where Avalonia asks for
/// nothing; a click doesn't, as it puts the caret where it's clicked; and a one-line field shows its start once it loses focus,
/// as an <c>&lt;input&gt;</c> does, where a <c>&lt;textarea&gt;</c> keeps its lines.</para>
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
    /// following each new template, and keeps the field's own scroll as Chromium's: the selection or caret brought into view on
    /// focus that isn't a click, and, for a <paramref name="oneLine"/> field, its start shown when it loses focus.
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
    /// Chromium's <c>focus()</c> reveals the selection, or the caret, in the field's own scroller: from code, by a label or an
    /// item, by Tab (which selects a one-line field's text, whose start then shows). Not the page, which a scroller brings to the
    /// field (<c>ScrollViewer.BringIntoViewOnFocusChange</c>). Not for a click, which puts the caret where it's clicked. After
    /// the field's own work on focus (Tab's select-all, and its caret's request), and after the next layout if the text isn't
    /// laid out yet, a value set just before focus or a host that changes its layout on focus: at <c>Loaded</c>, after the layout
    /// and after the caret's request, which Avalonia posts at its internal <c>AfterRender</c>.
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
        if (e.NavigationMethod == NavigationMethod.Pointer || _at is not TextPresenter presenter)
        {
            return;
        }

        if (presenter.IsMeasureValid && presenter.IsArrangeValid)
        {
            RevealSelection(presenter);
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (epoch == _epoch)
                {
                    RevealSelection(presenter);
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
        if (_oneLine && ReferenceEquals(e.Source, _field))
        {
            Dispatcher.UIThread.Post(ShowStartIfBlurred, DispatcherPriority.Normal);
        }
    }

    private void ShowStartIfBlurred()
    {
        if (_field.IsKeyboardFocusWithin || _waitingForMenu)
        {
            return;
        }

        if (_field.ContextFlyout is { IsOpen: true } flyout)
        {
            _waitingForMenu = true;
            flyout.Closed += OnFlyoutClosed;
            return;
        }

        if (_field.ContextMenu is { IsOpen: true } menu)
        {
            _waitingForMenu = true;
            menu.Closed += OnMenuClosed;
            return;
        }

        if (OwnScroller() is { } viewer && viewer.Offset.X != 0)
        {
            viewer.SetCurrentValue(ScrollViewer.OffsetProperty, viewer.Offset.WithX(0));
        }
    }

    private void OnFlyoutClosed(object? sender, EventArgs e)
    {
        ((FlyoutBase)sender!).Closed -= OnFlyoutClosed;
        AfterMenu();
    }

    private void OnMenuClosed(object? sender, RoutedEventArgs e)
    {
        ((ContextMenu)sender!).Closed -= OnMenuClosed;
        AfterMenu();
    }

    /// <summary>After the menu closes, and after the focus it gives back, if it does.</summary>
    private void AfterMenu()
    {
        _waitingForMenu = false;
        Dispatcher.UIThread.Post(ShowStartIfBlurred, DispatcherPriority.Loaded);
    }

    /// <summary>
    /// The selection's box, or with no selection the caret's, as the presenter's own request has it, brought into view in the
    /// field's own scroller with the least scroll. A box wider than the scroller that covers it stays where it is: a one-line
    /// field whose text Tab selects is at its start, having gone back to it on blur, and shows its start, as Chromium does.
    /// </summary>
    private void RevealSelection(TextPresenter presenter)
    {
        if (!ReferenceEquals(_at, presenter) || !_field.IsKeyboardFocusWithin
            || presenter.FindAncestorOfType<ScrollContentPresenter>() is not { } scroller || !_field.IsVisualAncestorOf(scroller))
        {
            return;
        }

        var layout = presenter.TextLayout;
        var start = Math.Min(_field.SelectionStart, _field.SelectionEnd);
        var end = Math.Max(_field.SelectionStart, _field.SelectionEnd);
        var caret = layout.HitTestTextPosition(start == end ? presenter.CaretIndex : start).WithWidth(0);
        var box = start == end
            ? caret
            : layout.HitTestTextRange(start, end - start).Aggregate(caret, static (union, rect) => union.Union(rect));
        scroller.BringDescendantIntoView(presenter, box);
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
