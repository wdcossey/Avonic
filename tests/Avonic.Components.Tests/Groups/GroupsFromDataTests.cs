using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Themes.Simple;
using Avalonia.VisualTree;
using Avonic.Components.Controls;
using Avonic.Components.Tests.Controls;
using Avonic.Components.Tests.Gestures;
using Avonic.Themes;

namespace Avonic.Components.Tests.Groups;

/// <summary>
/// The groups filled from a view model's list, each way an app would (#457): every row of the table in
/// <c>docs/infra/groups-from-data/README.md</c>. A test whose name ends in <c>_Today</c> pins a gap in that table, so the page stays
/// true: when it fails because the gap has gone, turn it round and change the row.
/// </summary>
public class GroupsFromDataTests
{
    // ── The view model and the ways ──────────────────────────────────────────────────────────

    internal sealed class Row(string id)
    {
        public string Id { get; } = id;

        public string Text => "Row " + Id;
    }

    internal sealed class Model(params string[] ids) : INotifyPropertyChanged
    {
        private object? _value;

        public event PropertyChangedEventHandler? PropertyChanged;

        public ObservableCollection<Row> Rows { get; } = new(ids.Select(id => new Row(id)));

        public object? Value
        {
            get => _value;
            set
            {
                _value = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }

        public void Add(params string[] added)
        {
            foreach (var id in added)
            {
                Rows.Add(new Row(id));
            }
        }
    }

    public enum Way
    {
        /// <summary><c>ItemsSource</c> on the group.</summary>
        OnTheGroup,

        /// <summary>An <see cref="ItemsControl"/> with the <c>ItemsSource</c>, inside the group.</summary>
        ItemsControlInside,

        /// <summary>An <see cref="AvonicList"/> with the <c>ItemsSource</c>, inside the group.</summary>
        ListInside,
    }

    private static T Fill<T>(T group, Func<Control> row, Way way = Way.OnTheGroup, bool horizontal = false)
        where T : ItemsControl
    {
        var source = way switch
        {
            Way.OnTheGroup => group,
            Way.ItemsControlInside => new ItemsControl(),
            _ => new AvonicList(),
        };
        source.ItemTemplate = new FuncDataTemplate<Row>((_, _) => row());
        source.Bind(ItemsControl.ItemsSourceProperty, new Binding(nameof(Model.Rows)));
        if (source != group)
        {
            if (horizontal)
            {
                source.ItemsPanel = new FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal });
            }

            group.Items.Add(source);
        }

        return group;
    }

    private static T Bound<T>(T control, AvaloniaProperty property, string path)
        where T : Control
    {
        control.Bind(property, new Binding(path));
        return control;
    }

    private static AvonicLabel Label() => Bound(new AvonicLabel(), ContentControl.ContentProperty, nameof(Row.Text));

    /// <summary>A window as an app's: <c>SimpleTheme</c>, which has <see cref="ItemsControl"/>'s template, and Avonic's over it.</summary>
    private sealed class Stage : IDisposable
    {
        private readonly IStyle[] _themes = [new SimpleTheme(), new AvonicTheme()];

        public Stage(Control content, Model model)
        {
            Application.Current!.Styles.AddRange(_themes);
            content.DataContext = model;
            Scene = new Scene(content, 800);
            Settle();
        }

        public Scene Scene { get; }

        public Window Window => Scene.Window;

        public void Dispose()
        {
            Scene.Dispose();
            foreach (var theme in _themes)
            {
                Application.Current!.Styles.Remove(theme);
            }
        }
    }

    private static Stage Show(Control content, Model model) => new(content, model);

    private static void Settle()
    {
        AvonicTabsTests.Settle();
        GestureTests.Render();
        AvonicTabsTests.Settle();
    }

    /// <summary>The ids of the rows whose <typeparamref name="T"/> is so, as they're shown: down, then across.</summary>
    private static string Ids<T>(Visual root, Func<T, bool>? which = null)
        where T : Control =>
        string.Join(",", root.GetVisualDescendants().OfType<T>()
            .Where(control => which?.Invoke(control) != false)
            .Select(control => (At: control.TranslatePoint(default, root)!.Value, Id: (control.DataContext as Row)?.Id ?? "?"))
            .OrderBy(shown => shown.At.Y).ThenBy(shown => shown.At.X)
            .Select(shown => shown.Id));

    private static T Child<T>(Visual root, string id)
        where T : Control =>
        root.GetVisualDescendants().OfType<T>().First(control => (control.DataContext as Row)?.Id == id);

    private static void Tap(Stage stage, Visual target) => AvonicTabsTests.Tap(stage.Scene, AvonicTabsTests.Centre(target, stage.Scene));

    private static bool Has(StyledElement element, string pseudoClass) => element.Classes.Contains(pseudoClass);

    /// <summary>
    /// What a group with a value does as its rows change: <paramref name="chosen"/> is how a child shows that it's the value's, and
    /// <paramref name="target"/> what to tap in it, or null for a group whose own tap chooses nothing.
    /// </summary>
    private static void Follows<T>(Func<Control> make, Func<T, bool> chosen, Func<T, Visual>? target, Action<Visual, Model>? after = null)
        where T : Control
    {
        // The value before the rows, which come once it's shown.
        var model = new Model { Value = "b" };
        using (var late = Show(make(), model))
        {
            model.Add("a", "b", "c");
            Settle();
            Assert.Equal("a,b,c", Ids<T>(late.Window));
            Assert.Equal("b", Ids(late.Window, chosen));
            Assert.Equal("b", model.Value);
        }

        model = new Model("a", "b", "c");
        using var scene = Show(make(), model);
        var root = scene.Window;
        model.Value = "c";
        Settle();
        Assert.Equal("c", Ids(root, chosen));

        void Choose(string id)
        {
            if (target is null)
            {
                model.Value = id;
            }
            else
            {
                Tap(scene, target(Child<T>(root, id)));
            }

            Settle();
            Assert.Equal(id, model.Value);
            Assert.Equal(id, Ids(root, chosen));
        }

        Choose("a");

        // Added in the middle and last.
        model.Rows.Insert(1, new Row("d"));
        model.Add("e");
        Settle();
        Assert.Equal("a,d,b,c,e", Ids<T>(root));
        Assert.Equal("a", Ids(root, chosen));
        Choose("e");

        // The value's row comes after it, and goes.
        model.Value = "z";
        Settle();
        Assert.Equal("", Ids(root, chosen));
        model.Add("z");
        Settle();
        Assert.Equal("z", Ids(root, chosen));
        model.Rows.RemoveAt(5);
        Settle();
        Assert.Equal("z", model.Value);
        Assert.Equal("", Ids(root, chosen));

        // Another replaced, then the chosen one, by an equal, and moved.
        model.Value = "b";
        model.Rows[0] = new Row("x");
        Settle();
        Assert.Equal("x,d,b,c,e", Ids<T>(root));
        Assert.Equal("b", Ids(root, chosen));
        model.Rows[2] = new Row("b");
        Settle();
        Assert.Equal("b", Ids(root, chosen));
        model.Rows.Move(2, 0);
        Settle();
        Assert.Equal("b,x,d,c,e", Ids<T>(root));
        Assert.Equal("b", Ids(root, chosen));
        after?.Invoke(root, model);
    }

    // ── Radio group ──────────────────────────────────────────────────────────────────────────

    private static AvonicRadioGroup RadioGroup(Way way, bool inItem) =>
        Bound(Fill(new AvonicRadioGroup(), () =>
        {
            var radio = Bound(Bound(new AvonicRadio(), AvonicRadio.ValueProperty, nameof(Row.Id)), ContentControl.ContentProperty, nameof(Row.Text));
            return inItem ? new AvonicItem { Content = radio } : radio;
        }, way), AvonicRadioGroup.ValueProperty, nameof(Model.Value));

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup, false)]
    [InlineData(Way.OnTheGroup, true)]
    [InlineData(Way.ItemsControlInside, false)]
    [InlineData(Way.ListInside, true)]
    public void Radio_Group(Way way, bool inItem) =>
        Follows<AvonicRadio>(() => RadioGroup(way, inItem), radio => Has(radio, ":checked"), radio => radio, (root, model) =>
        {
            Assert.Equal("b", Ids<AvonicRadio>(root, radio => radio.IsTabStop));

            model.Value = null;
            model.Rows.Clear();
            model.Add("p", "q");
            Settle();
            Assert.Equal("p", Ids<AvonicRadio>(root, radio => radio.IsTabStop));
        });

    // ── Segment ──────────────────────────────────────────────────────────────────────────────

    private static AvonicSegment Segment(Way way) =>
        Bound(Fill(new AvonicSegment(), () =>
        {
            var button = Bound(new AvonicSegmentButton(), AvonicSegmentButton.ValueProperty, nameof(Row.Id));
            button.Items.Add(Label());
            return button;
        }, way, horizontal: true), AvonicSegment.ValueProperty, nameof(Model.Value));

    private static double[] Widths<T>(Visual root)
        where T : Control =>
        [.. root.GetVisualDescendants().OfType<T>().Select(control => Math.Round(control.Bounds.Width)).Distinct()];

    [AvaloniaFact]
    public void Segment_On_The_Group() =>
        Follows<AvonicSegmentButton>(() => Segment(Way.OnTheGroup), button => Has(button, ":checked"), button => button, (root, _) =>
            Assert.Equal([160d], Widths<AvonicSegmentButton>(root)));

    // The list is the segment's one column, at most md's 360 wide, so its buttons are as wide as their text, and one past the 360 takes
    // no tap.
    [AvaloniaTheory]
    [InlineData(Way.ItemsControlInside)]
    [InlineData(Way.ListInside)]
    public void Segment_From_A_List_Inside_Is_One_Column_Today(Way way)
    {
        var model = new Model("a", "b") { Value = "b" };
        using var scene = Show(Segment(way), model);
        Assert.Equal("b", Ids<AvonicSegmentButton>(scene.Window, button => Has(button, ":checked")));
        Assert.All(Widths<AvonicSegmentButton>(scene.Window), width => Assert.True(width < 180, $"{width}"));
        Tap(scene, Child<AvonicSegmentButton>(scene.Window, "a"));
        Assert.Equal("a", model.Value);

        model.Add("c", "d", "e");
        Settle();
        Tap(scene, Child<AvonicSegmentButton>(scene.Window, "e"));
        Assert.Equal("a", model.Value);
    }

    // ── Accordion group ──────────────────────────────────────────────────────────────────────

    private static AvonicAccordionGroup AccordionGroup(Way way) =>
        Bound(Fill(new AvonicAccordionGroup { Expand = AccordionGroupExpand.Inset, Animated = false }, () =>
            Bound(new AvonicAccordion
            {
                HeaderContent = new AvonicItem { Content = Label() },
                ContentContent = new TextBlock { Text = "Content" },
            }, AvonicAccordion.ValueProperty, nameof(Row.Id)), way), AvonicAccordionGroup.ValueProperty, nameof(Model.Value));

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void Accordion_Group(Way way) =>
        Follows<AvonicAccordion>(() => AccordionGroup(way), accordion => Has(accordion, ":expanded"),
            accordion => accordion.GetVisualDescendants().OfType<AvonicItem>().First(), (root, _) =>
            {
                // Ionic's :first-of-type and :last-of-type are the group's own children, so a list inside has neither: today's gap.
                var direct = way == Way.OnTheGroup;
                Assert.Equal(direct ? "b" : "", Ids<AvonicAccordion>(root, accordion => Has(accordion, ":first-in-group")));
                Assert.Equal(direct ? "e" : "", Ids<AvonicAccordion>(root, accordion => Has(accordion, ":last-in-group")));
            });

    // ── Reorder group ────────────────────────────────────────────────────────────────────────

    private static string DragFirstDown(Way way)
    {
        var model = new Model("a", "b", "c");
        var group = Fill(new AvonicReorderGroup { Disabled = false }, () =>
            new AvonicItem { Content = Label(), EndContent = new AvonicReorder() }, way);
        group.IonReorderEnd += (_, e) => e.Complete(model.Rows);
        using var scene = Show(group, model);

        var at = AvonicTabsTests.Centre(Child<AvonicReorder>(scene.Window, "a"), scene.Scene);
        scene.Window.MouseDown(at, MouseButton.Left);
        for (var y = 22; y <= 110; y += 22)
        {
            scene.Window.MouseMove(at + new Point(0, y));
            Settle();
        }

        scene.Window.MouseUp(at + new Point(0, 110), MouseButton.Left);
        Settle();
        return string.Join(",", model.Rows.Select(row => row.Id));
    }

    [AvaloniaFact]
    public void Reorder_Group_On_The_Group() => Assert.Equal("b,c,a", DragFirstDown(Way.OnTheGroup));

    // The list is the group's one child, so it's what a handle drags.
    [AvaloniaTheory]
    [InlineData(Way.ItemsControlInside)]
    [InlineData(Way.ListInside)]
    public void Reorder_Group_From_A_List_Inside_Moves_No_Row_Today(Way way) => Assert.Equal("a,b,c", DragFirstDown(way));

    // ── Tab bar and tabs ─────────────────────────────────────────────────────────────────────

    private static AvonicTabBar TabBar(Way way)
    {
        return Fill(new AvonicTabBar(), () =>
        {
            var button = Bound(new AvonicTabButton(), AvonicTabButton.TabProperty, nameof(Row.Id));
            button.Items.Add(Label());
            return button;
        }, way, horizontal: true);
    }

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void Tab_Bar(Way way) =>
        Follows<AvonicTabButton>(() => Bound(TabBar(way), AvonicTabBar.SelectedTabProperty, nameof(Model.Value)), button => button.Selected, target: null);

    /// <summary>Tabs whose pages an <see cref="ItemsControl"/> makes, and whose bar has the same rows.</summary>
    private static AvonicTabs Tabs()
    {
        var pages = new ItemsControl
        {
            ItemTemplate = new FuncDataTemplate<Row>((_, _) => Bound(new AvonicTab { Content = new Border() }, AvonicTab.TabProperty, nameof(Row.Id))),
            ItemsPanel = new FuncTemplate<Panel?>(() => new Panel()),
        };
        pages.Bind(ItemsControl.ItemsSourceProperty, new Binding(nameof(Model.Rows)));
        return new AvonicTabs { Content = pages, BottomContent = TabBar(Way.OnTheGroup) };
    }

    private static (string Shown, string Lit) State(Visual root) =>
        (Ids<AvonicTab>(root, tab => tab.IsActive), Ids<AvonicTabButton>(root, button => button.Selected));

    [AvaloniaFact]
    public void Tabs_There_At_The_Start_And_Added()
    {
        var model = new Model("a", "b", "c");
        using var scene = Show(Tabs(), model);
        Assert.Equal(("a", "a"), State(scene.Window));

        Tap(scene, Child<AvonicTabButton>(scene.Window, "b"));
        Assert.Equal(("b", "b"), State(scene.Window));

        model.Add("d");
        model.Rows.Insert(0, new Row("e"));
        Settle();
        Assert.Equal(("b", "b"), State(scene.Window));
        Tap(scene, Child<AvonicTabButton>(scene.Window, "d"));
        Assert.Equal(("d", "d"), State(scene.Window));
    }

    // The first is selected at the load, once, as in Ionic.
    [AvaloniaFact]
    public void Tabs_That_All_Come_Late_Show_None_Until_One_Is_Selected_Today()
    {
        var model = new Model();
        var tabs = Tabs();
        using var scene = Show(tabs, model);
        model.Add("a", "b");
        Settle();
        Assert.Equal(("", ""), State(scene.Window));

        Assert.True(tabs.Select("a"));
        Settle();
        Assert.Equal(("a", "a"), State(scene.Window));
    }

    [AvaloniaFact]
    public void Tabs_Whose_Selected_One_Is_Replaced_Show_None_Today()
    {
        var model = new Model("a", "b");
        var tabs = Tabs();
        using var scene = Show(tabs, model);

        model.Rows[0] = new Row("a");
        Settle();
        Assert.Equal("", State(scene.Window).Shown);

        Assert.True(tabs.Select("a"));
        Settle();
        Assert.Equal(("a", "a"), State(scene.Window));
    }

    [AvaloniaFact]
    public void Tabs_Whose_Selected_One_Is_Removed_Show_None_Today()
    {
        var model = new Model("a", "b");
        var tabs = Tabs();
        using var scene = Show(tabs, model);

        model.Rows.RemoveAt(0);
        Settle();
        Assert.Equal(("", ""), State(scene.Window));

        Assert.True(tabs.Select("b"));
        Settle();
        Assert.Equal(("b", "b"), State(scene.Window));
    }

    // ── Breadcrumbs, list ────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void Breadcrumbs(Way way)
    {
        var model = new Model();
        var group = Fill(new AvonicBreadcrumbs(), () => Bound(new AvonicBreadcrumb(), ContentControl.ContentProperty, nameof(Row.Text)), way, horizontal: true);
        using var scene = Show(group, model);
        string Active() => Ids<AvonicBreadcrumb>(scene.Window, crumb => crumb.Active);

        model.Add("a", "b", "c");
        Settle();
        Assert.Equal("c", Active());
        model.Add("d");
        Settle();
        Assert.Equal("d", Active());
        model.Rows.RemoveAt(3);
        Settle();
        Assert.Equal("c", Active());
        model.Rows[2] = new Row("x");
        Settle();
        Assert.Equal("x", Active());

        group.MaxItems = 2;
        model.Add("e", "f");
        Settle();
        Assert.Equal("b,x,e", Ids<AvonicBreadcrumb>(scene.Window, crumb => Has(crumb, ":collapsed")));
    }

    // A panel that a list makes keeps its logical children in the order they came, which the breadcrumbs read.
    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup, "c", "b")]
    [InlineData(Way.ItemsControlInside, "d", "c")]
    public void Breadcrumbs_From_A_List_Inside_Take_The_Newest_For_The_Last_Today(Way way, string added, string moved)
    {
        var model = new Model("a", "b", "c");
        var group = Fill(new AvonicBreadcrumbs(), () => Bound(new AvonicBreadcrumb(), ContentControl.ContentProperty, nameof(Row.Text)), way, horizontal: true);
        using var scene = Show(group, model);
        Assert.Equal("c", Ids<AvonicBreadcrumb>(scene.Window, crumb => crumb.Active));

        model.Rows.Insert(1, new Row("d"));
        Settle();
        Assert.Equal(added, Ids<AvonicBreadcrumb>(scene.Window, crumb => crumb.Active));

        model.Rows.RemoveAt(1);
        model.Rows.Move(2, 0);
        Settle();
        Assert.Equal(moved, Ids<AvonicBreadcrumb>(scene.Window, crumb => crumb.Active));
    }

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void An_Inset_Lists_Last_Item_Has_No_Line(Way way)
    {
        var model = new Model();
        using var scene = Show(Fill(new AvonicList { Inset = true }, () => new AvonicItem { Content = Label() }, way), model);
        string NoLine() => Ids<AvonicItem>(scene.Window, item =>
            item.GetVisualDescendants().OfType<Border>().First(border => border.Name == "PART_Inner").BorderThickness.Bottom == 0);

        model.Add("a", "b", "c");
        Settle();
        Assert.Equal("c", NoLine());
        model.Add("d");
        Settle();
        Assert.Equal("d", NoLine());
        model.Rows.RemoveAt(3);
        Settle();
        Assert.Equal("c", NoLine());
        model.Rows[2] = new Row("e");
        Settle();
        Assert.Equal("e", NoLine());
        model.Rows.Move(2, 0);
        Settle();
        Assert.Equal("b", NoLine());
    }

    // ── Buttons, row ─────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void Buttons(Way way)
    {
        var model = new Model("a", "b");
        using var scene = Show(Fill(new AvonicButtons(), () => Bound(new AvonicButton(), ContentControl.ContentProperty, nameof(Row.Text)), way, horizontal: true), model);
        model.Add("c");
        Settle();

        Assert.Equal("a,b,c", Ids<AvonicButton>(scene.Window, button => Has(button, ":in-buttons")));
    }

    [AvaloniaFact]
    public void Row_Of_Cols()
    {
        var model = new Model("a", "b");
        using var scene = Show(Fill(new AvonicRow(), () => new AvonicCol { Content = Label() }), model);
        Assert.Equal([400d], Widths<AvonicCol>(scene.Window));

        model.Add("c", "d");
        Settle();
        Assert.Equal([200d], Widths<AvonicCol>(scene.Window));
    }

    // The list is the row's one child, which isn't a col.
    [AvaloniaTheory]
    [InlineData(Way.ItemsControlInside)]
    [InlineData(Way.ListInside)]
    public void Row_Of_Cols_From_A_List_Inside_Does_Not_Share_The_Width_Today(Way way)
    {
        using var scene = Show(Fill(new AvonicRow(), () => new AvonicCol { Content = Label() }, way), new Model("a", "b"));

        Assert.DoesNotContain(400d, Widths<AvonicCol>(scene.Window));
    }

    // ── Item options ─────────────────────────────────────────────────────────────────────────

    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup)]
    [InlineData(Way.ItemsControlInside)]
    public void Item_Options_Do_Not_Know_Their_Outer_One_Today(Way way)
    {
        AvonicItemSliding Sliding(AvonicItemOptions options) => new() { Items = { new AvonicItem { Content = "Row" }, options } };
        string Outer(Stage scene) => Ids<AvonicItemOption>(scene.Window, option => Has(option, ":outer-end"));

        var written = Sliding(new AvonicItemOptions { Items = { new AvonicItemOption { DataContext = new Row("a") }, new AvonicItemOption { DataContext = new Row("b") } } });
        using (var scene = Show(written, new Model()))
        {
            written.Open(ItemOptionsSide.End);
            Settle();
            Assert.Equal("b", Outer(scene));
        }

        var fed = Sliding(Fill(new AvonicItemOptions(), () => Bound(new AvonicItemOption(), ContentControl.ContentProperty, nameof(Row.Text)), way, horizontal: true));
        using (var scene = Show(fed, new Model("a", "b")))
        {
            fed.Open(ItemOptionsSide.End);
            Settle();
            Assert.Equal("a,b", Ids<AvonicItemOption>(scene.Window));
            Assert.Equal("", Outer(scene));
        }
    }

    // ── Picker ───────────────────────────────────────────────────────────────────────────────

    private static string ActiveOption(Visual root) => Ids<AvonicPickerColumnOption>(root, option => Has(option, ":option-active"));

    [AvaloniaFact]
    public void A_Picker_Column_Whose_Value_Is_The_Item()
    {
        var model = new Model("a", "b", "c");
        model.Value = model.Rows[1];
        var column = Bound(Fill(new AvonicPickerColumn(), Label), AvonicPickerColumn.ValueProperty, nameof(Model.Value));
        using var scene = Show(column, model);

        Assert.Equal(3, scene.Window.GetVisualDescendants().OfType<AvonicPickerColumnOption>().Count());
        Assert.Equal("b", ActiveOption(scene.Window));
        Assert.Same(model.Rows[1], model.Value);
    }

    // The column wraps each item in an option, whose own value is the item, so the template's is an option inside an option. In a list
    // inside it, the options aren't the column's.
    [AvaloniaTheory]
    [InlineData(Way.OnTheGroup, 6)]
    [InlineData(Way.ItemsControlInside, 3)]
    public void A_Picker_Column_Whose_Templates_Root_Is_An_Option_Shows_No_Choice_Today(Way way, int options)
    {
        var model = new Model("a", "b", "c") { Value = "b" };
        var column = Bound(Fill(new AvonicPickerColumn(), () => Bound(new AvonicPickerColumnOption { Content = "Row" }, AvonicPickerColumnOption.ValueProperty, nameof(Row.Id)), way),
            AvonicPickerColumn.ValueProperty, nameof(Model.Value));
        using var scene = Show(column, model);

        Assert.Equal(options, scene.Window.GetVisualDescendants().OfType<AvonicPickerColumnOption>().Count());
        Assert.Equal("", ActiveOption(scene.Window));
    }

    [AvaloniaFact]
    public void A_Pickers_Columns_From_Data_Do_Not_Know_Their_Picker_Today()
    {
        using var scene = Show(Fill(new AvonicPicker(), () => new AvonicPickerColumn { Items = { new AvonicPickerColumnOption { Value = 1, Content = "1" } } }), new Model("a", "b"));

        var columns = scene.Window.GetVisualDescendants().OfType<AvonicPickerColumn>().ToList();
        Assert.Equal(2, columns.Count);
        Assert.DoesNotContain(columns, column => Has(column, ":in-picker"));
    }

    // ── Segment view ─────────────────────────────────────────────────────────────────────────

    /// <summary>A segment and a view with the same rows, whose contents are named by them, after a tap on the third button.</summary>
    private static (string Named, double[] Widths, Vector Offset) SegmentView(Way way)
    {
        using var clock = new TestClock();
        var model = new Model("a", "b", "c") { Value = "a" };
        var segment = Bound(Fill(new AvonicSegment(), () =>
        {
            var button = Bound(Bound(new AvonicSegmentButton(), AvonicSegmentButton.ValueProperty, nameof(Row.Id)), AvonicSegmentButton.ContentIdProperty, nameof(Row.Id));
            button.Items.Add(Label());
            return button;
        }), AvonicSegment.ValueProperty, nameof(Model.Value));
        var view = Fill(new AvonicSegmentView { Height = 100 },
            () => Bound(new AvonicSegmentContent { Content = Label() }, StyledElement.NameProperty, nameof(Row.Id)), way, horizontal: true);
        using var scene = Show(new StackPanel { Children = { segment, view } }, model);

        Tap(scene, Child<AvonicSegmentButton>(scene.Window, "c"));
        Assert.Equal("c", model.Value);
        for (var at = 16; at <= 2000; at += 16)
        {
            clock.At(at);
            AvonicTabsTests.Settle();
        }

        return (string.Join(",", view.GetVisualDescendants().OfType<AvonicSegmentContent>().Select(content => content.Name)),
            Widths<AvonicSegmentContent>(view), view.GetVisualDescendants().OfType<ScrollViewer>().First().Offset);
    }

    [AvaloniaFact]
    public void A_Segment_View_Whose_Contents_Are_Named_From_The_Data()
    {
        var (named, widths, offset) = SegmentView(Way.OnTheGroup);

        Assert.Equal("a,b,c", named);
        Assert.Equal([800d], widths);
        Assert.Equal(new Vector(1600, 0), offset);
    }

    // The list is the view's one child, so its contents aren't a page each.
    [AvaloniaTheory]
    [InlineData(Way.ItemsControlInside)]
    [InlineData(Way.ListInside)]
    public void A_Segment_View_From_A_List_Inside_Has_No_Pages_Today(Way way)
    {
        var (named, widths, offset) = SegmentView(way);

        Assert.Equal("a,b,c", named);
        Assert.DoesNotContain(800d, widths);
        Assert.Equal(default, offset);
    }
}
