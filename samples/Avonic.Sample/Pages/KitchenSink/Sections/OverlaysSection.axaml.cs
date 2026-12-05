using Avalonia.Interactivity;

namespace Avonic.Sample.Pages.KitchenSink;

/// <summary>
/// ion-alert, ion-action-sheet, ion-modal, ion-popover, ion-toast, ion-loading, ion-picker, ion-menu, ion-select's interfaces and
/// ion-datetime-button: a button for each, marked with <see cref="KitchenSinkSection.OpensProperty"/>.
/// </summary>
public partial class OverlaysSection : KitchenSinkSection
{
    public OverlaysSection() => InitializeComponent();

    /// <summary>The full-screen modal's Close: Ionic's <c>dismiss()</c>, with no data and no role.</summary>
    private void OnCloseModal(object? sender, RoutedEventArgs e) => _ = KsModal.Dismiss();
}
