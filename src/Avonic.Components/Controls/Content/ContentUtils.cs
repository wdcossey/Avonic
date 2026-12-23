using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic's <c>utils/content</c>: how a control finds the content it scrolls with. <see cref="AvonicInfiniteScroll"/> and
/// <see cref="AvonicReorderGroup"/> call <see cref="FindClosestIonContent"/> and <see cref="GetScrollElement"/>, as their
/// <c>.js</c> does; <see cref="AvonicRefresher"/> finds its content its own way (<c>closest('ion-content')</c>, in its fixed slot),
/// then a scroll host in it with <see cref="FindScrollHost"/>, and calls <see cref="GetScrollElementWithin"/>.
/// </summary>
internal static class ContentUtils
{
    /// <summary>
    /// <c>findRefresherScrollHost</c> (8.8.18), which is <c>contentEl.querySelector('.ion-content-scroll-host')</c>, as 8.8.1's
    /// refresher wrote it, so a refresher pairs with this one host only: the first control in <paramref name="content"/>, in document
    /// order, with <see cref="AvonicContent.ScrollHostClass"/>. What an app puts in it, as a <c>querySelector</c> searches the light
    /// DOM and not the content's shadow root: its <see cref="AvonicContent.Content"/> and <see cref="AvonicContent.FixedContent"/>,
    /// in that order, and their logical descendants, as the slots' presenters, not the content, are their logical parents. The slots
    /// have no order between them here; the content's own comes first, as it's where a virtual scroller is. Content that is data,
    /// shown through a template, isn't searched.
    /// </summary>
    public static Control? FindScrollHost(AvonicContent content) =>
        FindScrollHostIn(content.Content) ?? FindScrollHostIn(content.FixedContent);

    private static Control? FindScrollHostIn(object? slot)
    {
        if (slot is not Control root)
        {
            return null;
        }

        foreach (var logical in root.GetSelfAndLogicalDescendants())
        {
            if (logical is Control control && control.Classes.Contains(AvonicContent.ScrollHostClass))
            {
                return control;
            }
        }

        return null;
    }

    /// <summary>
    /// <c>getScrollElement(host)</c>, for a caller outside the host: as <see cref="GetScrollElement"/> for a content or a
    /// <see cref="ScrollViewer"/>; otherwise the first <see cref="ScrollViewer"/> in it, depth first, such as a <c>ListBox</c>'s
    /// template has, as a host with the class scrolls itself in a browser and only a <see cref="ScrollViewer"/> can here. So the class
    /// goes on the control that scrolls, as in Ionic: on a panel around a <c>TextBox</c> and a list, the text box's would be first.
    /// Null while the host's template isn't applied yet, which a layout pass does.
    /// </summary>
    public static ScrollViewer? GetScrollElementWithin(Control host)
    {
        if (host is AvonicContent or ScrollViewer)
        {
            return OwnScrollElement(host);
        }

        return host.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
    }

    /// <summary>A content's scroll element, or a <see cref="ScrollViewer"/> itself.</summary>
    private static ScrollViewer? OwnScrollElement(Control host) => host switch
    {
        AvonicContent content => content.GetScrollElement(),
        ScrollViewer scroller => scroller,
        _ => null,
    };

    /// <summary>
    /// How far below the top of what scrolls <c>position: sticky; top: 0</c> sticks: a scroll container's own
    /// <c>padding-top</c>. That's the <see cref="ScrollViewer"/>'s padding, and in an <see cref="AvonicContent"/>, whose scroller
    /// has it on the part inside, <c>.inner-scroll</c>'s: <c>--padding-top</c> and, when it's fullscreen, <c>--offset-top</c>. What's
    /// at the bottom (<c>--keyboard-offset</c>, a footer) doesn't change it, as measured.
    /// </summary>
    public static double GetScrollportTop(ScrollViewer scroller) =>
        scroller.Padding.Top + ((scroller.TemplatedParent as AvonicContent)?.InnerScrollPaddingTop ?? 0);

    /// <summary>
    /// <c>findClosestIonContent</c>: <c>el.closest('ion-content, .ion-content-scroll-host')</c>, which starts at the element itself
    /// and stops at the first <see cref="AvonicContent"/>, or control with <see cref="AvonicContent.ScrollHostClass"/>.
    /// </summary>
    public static Control? FindClosestIonContent(Visual el)
    {
        foreach (var visual in el.GetSelfAndVisualAncestors())
        {
            if (visual is AvonicContent || (visual is Control control && control.Classes.Contains(AvonicContent.ScrollHostClass)))
            {
                return (Control)visual;
            }
        }

        return null;
    }

    /// <summary>
    /// <c>getScrollElement(host)</c>: an <see cref="AvonicContent"/>'s <see cref="AvonicContent.GetScrollElement"/>, which a replaced
    /// template may not have. A host with the class scrolls itself in a browser; here only a <see cref="ScrollViewer"/> can, so it's
    /// the host, or the nearest one around <paramref name="from"/> on the way up to it, as a <c>ListBox</c>'s template has.
    /// </summary>
    public static ScrollViewer? GetScrollElement(Control host, Visual from)
    {
        if (host is AvonicContent or ScrollViewer)
        {
            return OwnScrollElement(host);
        }

        for (var visual = from; visual is not null && !ReferenceEquals(visual, host); visual = visual.GetVisualParent())
        {
            if (visual is ScrollViewer inside)
            {
                return inside;
            }
        }

        return null;
    }
}
