using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.VisualTree;

namespace Avonic.Components.Behaviors;

/// <summary>
/// Ionic's <c>attachComponent</c>, the part that makes the element: a page from any form an app gives a component in, for an
/// <see cref="Controls.AvonicNav"/>'s pages and an <see cref="Controls.AvonicTab"/>'s.
/// </summary>
internal static class ComponentBuilder
{
    /// <summary>Whether <paramref name="component"/> is a view model, which a data template builds, so only from inside the tree.</summary>
    public static bool NeedsTemplate(object component) => component is not (Control or Type or Func<Control>);

    /// <summary>
    /// The page forms, in order: a control, a <see cref="Type"/>, a factory, then anything else through a data template found from
    /// <paramref name="host"/>. It throws when the form makes no page, or one that's already in the tree.
    /// </summary>
    public static Control Build(Control host, object component)
    {
        var page = Make(host, component);
        if (page.Parent is not null || page.GetVisualParent() is not null)
        {
            // A DOM element would move; an Avalonia control has one parent, so it has to leave the other first.
            throw new InvalidOperationException("The page is already in the tree: remove it from its parent, or pop it, first.");
        }

        if (NeedsTemplate(component))
        {
            // Only once it's this host's page: a view locator can give a view that another shows.
            page.DataContext = component;
        }

        return page;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2067", Justification = "A page's Type comes as an object, which can't carry an annotation: a " +
        "trimmed app keeps its constructor, or gives a Func<Control>, as docs/components/ion-nav/README.md says.")]
    private static Control Make(Control host, object component)
    {
        switch (component)
        {
            case Control control:
                return control;
            case Type type when typeof(Control).IsAssignableFrom(type):
                return (Control)(Activator.CreateInstance(type)
                    ?? throw new InvalidOperationException($"{type} could not be made."));
            case Func<Control> factory:
                return factory() ?? throw new InvalidOperationException("A page factory returned null.");
            case Type type:
                throw new InvalidOperationException($"A page Type is a Control's, not {type}.");
            default:
                // The framework's delegate: Avalonia's data templates, the host's, its ancestors' and the application's.
                var template = host.FindDataTemplate(component)
                    ?? throw new InvalidOperationException(
                        $"framework delegate is missing: no data template builds a page for {component.GetType()}.");
                return template.Build(component)
                    ?? throw new InvalidOperationException($"The data template for {component.GetType()} built nothing.");
        }
    }
}
