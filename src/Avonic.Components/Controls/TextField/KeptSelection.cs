using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// A text field that keeps its selection when it loses focus, as Chromium's does, where Avalonia's text box clears it (#340): focus
/// from code has it back, and typing replaces it. Measured on Ionic 9.0.11: Chromium doesn't paint it while the field isn't
/// focused, but does while its window isn't active, or its own context menu is open; a value set in code collapses it.
/// </summary>
/// <remarks>
/// <para>Avalonia's own properties for both, <c>ClearSelectionOnLostFocus</c> and <c>IsInactiveSelectionHighlightEnabled</c>, at
/// style priority: made in the field's constructor, an app's style for them wins; a plain <see cref="TextBox"/> in a template is
/// found after its styles, which then lose. The text box hides the highlight at each blur, the menu's and the window's too, so
/// it's shown again for those until the menu closes or the window is active again.</para>
/// <para>A right press, or a finger's hold, on a field that isn't focused clears the selection, which isn't seen: Avalonia's text
/// box would take a press on it for one on a selection, and offer to copy it. Chromium's press focuses the field, its caret where
/// it's pressed.</para>
/// </remarks>
internal sealed class KeptSelection
{
    private static readonly ConditionalWeakTable<TextBox, KeptSelection> Fields = new();

    private readonly TextBox _field;
    private TextPresenter? _presenter;
    private Interactive? _root;
    private WindowBase? _inactiveWindow;
    private bool _lostToNothing;
    private bool _waitingForMenu;

    private KeptSelection(TextBox field)
    {
        _field = field;
        field.SetValue(TextBox.ClearSelectionOnLostFocusProperty, false, BindingPriority.Style);
        field.SetValue(TextBox.IsInactiveSelectionHighlightEnabledProperty, false, BindingPriority.Style);
        field.TemplateApplied += (_, e) => FollowTemplate(e.NameScope.Find<TextPresenter>("PART_TextPresenter"));
        field.LostFocus += OnLostFocus;
        field.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        FollowTemplate(field.GetVisualDescendants().OfType<TextPresenter>()
            .FirstOrDefault(presenter => presenter.Name == "PART_TextPresenter" && presenter.TemplatedParent == field));
    }

    /// <summary>Keeps <paramref name="field"/>'s selection from now on. Once is enough.</summary>
    public static void Keep(TextBox field) => Fields.GetValue(field, static field => new KeptSelection(field));

    private void FollowTemplate(TextPresenter? presenter)
    {
        _root?.RemoveHandler(InputElement.HoldingEvent, OnHolding);
        _root = _field.GetVisualChildren().FirstOrDefault() as Interactive;

        // On the way up to the text box, which selects the word held.
        _root?.AddHandler(InputElement.HoldingEvent, OnHolding);
        _presenter = presenter;

        // A new presenter shows it, focused or not.
        ShowHighlight(_field.IsFocused);
    }

    private void OnLostFocus(object? sender, FocusChangedEventArgs e)
    {
        if (ReferenceEquals(e.Source, _field))
        {
            _lostToNothing = e.NewFocusedElement is null;
            Dispatcher.UIThread.Post(UpdateHighlight, DispatcherPriority.Normal);
        }
    }

    /// <summary>Once the focus has moved, and the window has said if it's active.</summary>
    private void UpdateHighlight()
    {
        if (_field.IsFocused || _waitingForMenu)
        {
            return;
        }

        _waitingForMenu = FieldBlur.WaitForMenu(_field, () =>
        {
            _waitingForMenu = false;
            UpdateHighlight();
        });
        var windowIsInactive = !_waitingForMenu && _lostToNothing && FieldBlur.WindowIsInactive(_field);
        WaitForWindow(windowIsInactive ? TopLevel.GetTopLevel(_field) as WindowBase : null);
        ShowHighlight(_waitingForMenu || windowIsInactive);
    }

    private void WaitForWindow(WindowBase? window)
    {
        if (_inactiveWindow is { } old)
        {
            old.Activated -= OnWindowActivated;
        }

        _inactiveWindow = window;
        if (window is not null)
        {
            window.Activated += OnWindowActivated;
        }
    }

    /// <summary>The window gives the focus back after this, to the field unless it has moved on.</summary>
    private void OnWindowActivated(object? sender, EventArgs e)
    {
        WaitForWindow(null);
        Dispatcher.UIThread.Post(UpdateHighlight, DispatcherPriority.Loaded);
    }

    private void ShowHighlight(bool show)
    {
        if (_presenter is not null)
        {
            // As the text box itself sets it.
            _presenter.ShowSelectionHighlight = show || _field.IsInactiveSelectionHighlightEnabled;
        }
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(_field).Properties.IsRightButtonPressed)
        {
            ClearIfUnseen();
        }
    }

    private void OnHolding(object? sender, HoldingRoutedEventArgs e)
    {
        if (e.HoldingState == HoldingState.Started && ClearIfUnseen())
        {
            // The word the text box selects now is seen, before the finger's release focuses the field.
            ShowHighlight(true);
        }
    }

    /// <summary>Clears the selection of a field that isn't focused, unless it's shown; whether it wasn't.</summary>
    private bool ClearIfUnseen()
    {
        if (_field.IsFocused || _presenter is { ShowSelectionHighlight: true })
        {
            return false;
        }

        _field.ClearSelection();
        return true;
    }
}
