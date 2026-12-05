using Avonic.Components.Controls;

namespace Avonic.Sample.Pages.KitchenSink;

/// <summary>ion-list, ion-list-header, ion-item, ion-item-divider, ion-item-group, ion-item-sliding, ion-reorder.</summary>
public partial class ListsSection : KitchenSinkSection
{
    public ListsSection() => InitializeComponent();

    /// <summary>What an Ionic app does in <c>ionReorderEnd</c>: complete the drag, so the item drops and the next drag can start.</summary>
    private void OnReorderEnd(object? sender, ReorderEndEventArgs e) => e.Complete();
}
