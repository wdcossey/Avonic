using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;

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
/// </remarks>
internal sealed class CaretStaysOutOfView
{
    private static readonly ConditionalWeakTable<TextBox, CaretStaysOutOfView> Fields = new();

    private readonly TextBox _field;
    private Control? _at;
    private bool _writing;
    private bool _fromCode;
    private int _caret;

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
                _helper._fromCode = true;
                _helper._caret = _helper._field.CaretIndex;
            }
        }
    }
}
