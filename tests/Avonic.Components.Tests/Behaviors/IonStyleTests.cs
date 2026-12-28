using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Themes.Simple;
using Avalonia.VisualTree;
using Avonic.Components.Behaviors;
using Avonic.Components.Controls;

namespace Avonic.Components.Tests.Behaviors;

/// <summary>
/// <c>ionStyle</c> with an app's listener that throws: <c>dispatchEvent</c> reports it and calls the rest, so the <c>ion-item</c> or
/// <c>ion-toolbar</c> around the control still hears it, where Avalonia's route stops at the handler that threw (#440).
/// </summary>
public class IonStyleTests
{
    /// <summary>The seven controls that raise it, and a class each gives its host.</summary>
    public static TheoryData<string, string> Raisers => new()
    {
        { "datetime", "datetime" },
        { "label", "label" },
        { "searchbar", "searchbar" },
        { "segment", "segment" },
        { "select", "interactive-disabled" },
        { "skeleton-text", "skeleton-text" },
        { "title", "title-default" },
    };

    private static Control Make(string name) => name switch
    {
        "datetime" => new AvonicDatetime(),
        "label" => new AvonicLabel { Content = "x" },
        "searchbar" => new AvonicSearchbar(),
        "segment" => new AvonicSegment(),
        "select" => new AvonicSelect { IsEnabled = false },
        "skeleton-text" => new AvonicSkeletonText(),
        "title" => new AvonicTitle { Content = "x" },
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };

    private static void Throws(Control target) =>
        target.AddHandler(IonStyle.IonStyleEvent, (_, _) => throw new InvalidOperationException("an app's handler"));

    [AvaloniaTheory]
    [MemberData(nameof(Raisers))]
    public void An_Item_Hears_A_Control_Whose_Handler_Threw(string name, string key)
    {
        using var log = new ErrorLog();
        var control = Make(name);
        Throws(control);
        var item = new AvonicItem { Content = control };
        using var scene = new Scene(item);

        Assert.True(log.HandlerThrew > 0);
        Assert.Contains(":item-" + key, item.Classes);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Raisers))]
    public void A_Toolbar_Hears_A_Control_Whose_Handler_Threw(string name, string key)
    {
        using var log = new ErrorLog();
        var control = Make(name);
        Throws(control);
        var toolbar = new AvonicToolbar { Content = control };
        using var scene = new Scene(toolbar);

        Assert.True(log.HandlerThrew > 0);
        Assert.Contains(":toolbar-" + key, toolbar.Classes);
    }

    [AvaloniaFact]
    public void An_Item_Hears_A_Later_Change_Past_A_Handler_Between_Them_That_Threw()
    {
        using var log = new ErrorLog();
        var label = new AvonicLabel { Content = "x" };
        var between = new StackPanel { Children = { label } };
        Throws(between);
        var item = new AvonicItem { Content = between };
        using var scene = new Scene(item);

        label.Position = LabelPosition.Stacked;

        Assert.Equal(2, log.HandlerThrew);
        Assert.Contains(":item-label-stacked", item.Classes);
    }

    /// <summary>An app's class handler on the host's own type, which Avalonia calls before the item's or the toolbar's.</summary>
    [AvaloniaFact]
    public void An_Item_And_A_Toolbar_Hear_It_Past_A_Handler_On_Themselves_That_Threw()
    {
        using var log = new ErrorLog();
        using var onItem = IonStyle.IonStyleEvent.AddClassHandler<AvonicItem>((_, _) => throw new InvalidOperationException("an app's handler"));
        using var onToolbar = IonStyle.IonStyleEvent.AddClassHandler<AvonicToolbar>((_, _) => throw new InvalidOperationException("an app's handler"));
        var item = new AvonicItem { Content = new AvonicLabel { Content = "x" } };
        var toolbar = new AvonicToolbar { Content = new AvonicTitle { Content = "x" } };
        using var scene = new Scene(new StackPanel { Children = { item, toolbar } });

        Assert.Equal(2, log.HandlerThrew);
        Assert.Contains(":item-label", item.Classes);
        Assert.Contains(":toolbar-title-default", toolbar.Classes);
    }

    // ── How often, and which host: with hosts that count ─────────────────────────────────────

    /// <summary>A host as the item and the toolbar are: it listens on the route and handles the event.</summary>
    private sealed class Host : Decorator, IIonStyleHost
    {
        public Host(Control child, bool throws = false)
        {
            Child = child;
            _throws = throws;
            AddHandler(IonStyle.IonStyleEvent, (_, e) => Hear(e));
        }

        private readonly bool _throws;

        public List<(object? Source, IReadOnlyDictionary<string, bool> Styles)> Heard { get; } = [];

        public void Hear(IonStyleEventArgs e)
        {
            e.Handled = true;
            Heard.Add((e.Source, e.Styles));
            if (_throws)
            {
                throw new InvalidOperationException("the host");
            }
        }
    }

    private static readonly Dictionary<string, bool> s_styles = new() { ["probe"] = true };

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_The_Nearest_Host_Hears_It_And_Once_Whether_Or_Not_A_Handler_Threw(bool throws)
    {
        using var log = new ErrorLog();
        var source = new Border();
        var inner = new Host(source);
        var outer = new Host(inner);
        using var scene = new Scene(outer);
        if (throws)
        {
            Throws(source);
        }

        IonStyle.Emit(source, s_styles);

        var (from, styles) = Assert.Single(inner.Heard);
        Assert.Same(source, from);
        Assert.Same(s_styles, styles);
        Assert.Empty(outer.Heard);
        Assert.Equal(throws ? 1 : 0, log.HandlerThrew);
    }

    /// <summary>A segment raises it again when its colour is set or taken away, with what its host already has.</summary>
    [AvaloniaFact]
    public void A_Segments_Colour_Set_Is_Heard_Past_A_Handler_That_Threw()
    {
        using var log = new ErrorLog();
        var segment = new AvonicSegment();
        Throws(segment);
        var host = new Host(segment);
        using var scene = new Scene(host);
        Assert.Single(host.Heard);

        segment.Color = "danger";

        Assert.Equal(2, host.Heard.Count);
        Assert.Equal(2, log.HandlerThrew);
    }

    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_Event_Handled_On_The_Way_Is_Not_Heard(bool byTheOneThatThrows)
    {
        using var log = new ErrorLog();
        var source = new Border();
        var between = new Decorator { Child = source };
        var host = new Host(between);
        using var scene = new Scene(host);
        source.AddHandler(IonStyle.IonStyleEvent, (_, e) =>
        {
            e.Handled = true;
            if (byTheOneThatThrows)
            {
                throw new InvalidOperationException("an app's handler");
            }
        });
        between.AddHandler(
            IonStyle.IonStyleEvent, (_, _) => throw new InvalidOperationException("an app's handler"), handledEventsToo: true);

        IonStyle.Emit(source, s_styles);

        Assert.Equal(1, log.HandlerThrew);
        Assert.Empty(host.Heard);
    }

    /// <summary>
    /// The listeners between the one that threw and the host are called too, as the DOM calls them: one that handles the event keeps
    /// it from the host, another that throws is logged, and each reads the control that raised it as the source.
    /// </summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_Handlers_After_The_Element_That_Threw_Are_Called_And_One_May_Handle_It(bool handles)
    {
        using var log = new ErrorLog();
        var source = new Border();
        var throwsToo = new Decorator { Child = source };
        var between = new Decorator { Child = throwsToo };
        var host = new Host(between);
        using var scene = new Scene(host);
        Throws(source);
        Throws(throwsToo);
        var heard = new List<object?>();
        between.AddHandler(IonStyle.IonStyleEvent, (_, e) =>
        {
            heard.Add(e.Source);
            e.Handled = handles;
        });

        IonStyle.Emit(source, s_styles);

        Assert.Equal([source], heard);
        Assert.Equal(handles ? [] : [source], host.Heard.Select(h => h.Source));
        Assert.Equal(2, log.HandlerThrew);
    }

    /// <summary>An app's class handler on the host's type, which Avalonia calls before the host's own.</summary>
    [AvaloniaFact]
    public void A_Handler_That_Throws_On_The_Host_Before_Its_Own_Does_Not_Keep_It_From_Hearing_Once()
    {
        using var log = new ErrorLog();
        var source = new Border();
        var host = new Host(source);
        var outer = new Host(host);
        using var scene = new Scene(outer);
        using var throws = IonStyle.IonStyleEvent.AddClassHandler<Host>((_, _) => throw new InvalidOperationException("an app's handler"));

        IonStyle.Emit(source, s_styles);

        Assert.Equal(1, log.HandlerThrew);
        Assert.Single(host.Heard);
        Assert.Empty(outer.Heard);
    }

    [AvaloniaTheory]
    [InlineData("on the host")]
    [InlineData("above it")]
    public void A_Handler_That_Throws_After_The_Host_Heard_It_Does_Not_Tell_It_Again(string where)
    {
        using var log = new ErrorLog();
        var source = new Border();
        var host = new Host(source);
        var outer = new Host(host);
        using var scene = new Scene(outer);
        (where == "on the host" ? host : outer).AddHandler(
            IonStyle.IonStyleEvent, (_, _) => throw new InvalidOperationException("an app's handler"), handledEventsToo: true);

        IonStyle.Emit(source, s_styles);

        Assert.Equal(1, log.HandlerThrew);
        Assert.Single(host.Heard);
        Assert.Empty(outer.Heard);
    }

    /// <summary>What the host's change sets off may be an app's code too: logged, wherever the host is told from.</summary>
    [AvaloniaTheory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_Host_That_Throws_Is_Told_Once_And_Logged(bool byEmit)
    {
        using var log = new ErrorLog();
        var source = new Border();
        var host = new Host(source, throws: true);
        using var scene = new Scene(host);
        using var throws = byEmit
            ? IonStyle.IonStyleEvent.AddClassHandler<Host>((_, _) => throw new InvalidOperationException("an app's handler"))
            : null;

        IonStyle.Emit(source, s_styles);

        Assert.Single(host.Heard);
        Assert.Equal(1, log.HandlerThrew);
        Assert.Equal(byEmit ? 1 : 0, log.Logged("A host told of an IonStyle threw"));
    }

    [AvaloniaFact]
    public void With_No_Host_A_Throw_Is_Only_Logged()
    {
        using var log = new ErrorLog();
        var source = new Border();
        Throws(source);
        using var scene = new Scene(source);

        IonStyle.Emit(source, s_styles);

        Assert.Equal(1, log.HandlerThrew);
    }

    /// <summary>The event's route goes on from a popup to where it's declared, so the host after a throw is found there too.</summary>
    [AvaloniaFact]
    public void A_Host_Around_A_Popup_Hears_What_Is_In_It_Past_A_Handler_That_Threw()
    {
        using var log = new ErrorLog();
        var source = new Border();
        var popup = new Popup { Child = source };
        var host = new Host(popup);
        using var scene = Scene.Styled(host, new SimpleTheme());  // for its window's overlay layer
        popup.IsOpen = true;

        IonStyle.Emit(source, s_styles);
        Assert.Single(host.Heard);

        Throws(source);
        IonStyle.Emit(source, s_styles);
        Assert.Equal(2, host.Heard.Count);

        // From the popup's own root too, whose visual parent is the overlay layer.
        Throws(source.GetVisualAncestors().OfType<OverlayPopupHost>().Single());
        IonStyle.Emit(source, s_styles);
        Assert.Equal(3, host.Heard.Count);
    }
}
