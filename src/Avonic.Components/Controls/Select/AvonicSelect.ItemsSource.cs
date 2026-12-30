using System.Collections;
using System.Collections.Specialized;
using System.Runtime.ExceptionServices;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.Metadata;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// <c>ion-select</c>'s options from data, an extension: what a framework's loop over its <c>ion-select-option</c>s is in Ionic. Each
/// item has an option, made at once and kept in <see cref="Items"/>, so the rest of the select reads it as one the app wrote.
/// </summary>
public partial class AvonicSelect
{
    /// <summary>Defines the <see cref="ItemsSource"/> property. An extension.</summary>
    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvonicSelect, IEnumerable?>(nameof(ItemsSource));

    /// <summary>Defines the <see cref="ItemTemplate"/> property. An extension.</summary>
    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<AvonicSelect, IDataTemplate?>(nameof(ItemTemplate));

    /// <summary>Defines the <see cref="DisplayMemberBinding"/> property. An extension.</summary>
    public static readonly StyledProperty<BindingBase?> DisplayMemberBindingProperty =
        AvaloniaProperty.Register<AvonicSelect, BindingBase?>(nameof(DisplayMemberBinding));

    /// <summary>
    /// The source, as Avalonia's <c>ItemsControl</c> reads one: it listens to the app's collection weakly, on the UI thread, so a
    /// collection that outlives the select doesn't keep it. Null while the options are the app's own <see cref="Items"/>.
    /// </summary>
    private ItemsSourceView? _source;

    /// <summary>The item each option in <see cref="Items"/> was made for, or <see cref="s_old"/> for one to make again.</summary>
    private readonly List<object?> _made = [];

    private static readonly object s_old = new();

    /// <summary><see cref="Items"/> are the source's, or still have those of one just taken away.</summary>
    private bool _fromSource;

    private bool _updating;
    private bool _updateAgain;

    /// <summary>Every option is to be made again at the next update, whichever items they're of.</summary>
    private bool _makeAll;

    /// <summary>The options are being changed for the source: several changes, read once after the last.</summary>
    private bool _changingOptions;

    /// <summary>
    /// The data to choose from: an <see cref="AvonicSelectOption"/> is made for each item, by <see cref="ItemTemplate"/> if there is
    /// one, and follows the collection if it's an <see cref="INotifyCollectionChanged"/>. An extension.
    /// </summary>
    /// <remarks>
    /// While it's set, <see cref="Items"/> has the options made for it and can't be changed; with options in <see cref="Items"/>
    /// already, setting it throws, as Avalonia's <see cref="ItemsControl.ItemsSource"/> does. <see cref="Value"/> is never changed by
    /// it: a value with no option shows no text until one comes. An item that is an <see cref="AvonicSelectOption"/> is its own option.
    /// </remarks>
    /// <exception cref="InvalidOperationException"><see cref="Items"/> has options of the app's own.</exception>
    public IEnumerable? ItemsSource { get => GetValue(ItemsSourceProperty); set => SetValue(ItemsSourceProperty, value); }

    /// <summary>
    /// The option for each item of <see cref="ItemsSource"/>: a template whose root is an <see cref="AvonicSelectOption"/>, with the
    /// item as its <c>DataContext</c>. An extension.
    /// </summary>
    /// <remarks>
    /// Without one, or for an item it doesn't match, the option's value is the item itself, and its text
    /// <see cref="DisplayMemberBinding"/>'s, or the item's <see cref="object.ToString"/>. A template with another root is the content of
    /// such an option: its text is read, and the value is the item.
    /// </remarks>
    /// <exception cref="InvalidOperationException"><see cref="DisplayMemberBinding"/> is set too.</exception>
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public IDataTemplate? ItemTemplate { get => GetValue(ItemTemplateProperty); set => SetValue(ItemTemplateProperty, value); }

    /// <summary>
    /// The text of each item of <see cref="ItemsSource"/>, a binding on the item, for an option whose value is the item itself. An
    /// extension.
    /// </summary>
    /// <exception cref="InvalidOperationException"><see cref="ItemTemplate"/> is set too.</exception>
    [AssignBinding]
    [InheritDataTypeFromItems(nameof(ItemsSource))]
    public BindingBase? DisplayMemberBinding
    {
        get => GetValue(DisplayMemberBindingProperty);
        set => SetValue(DisplayMemberBindingProperty, value);
    }

    /// <summary>
    /// Reads what one of the three properties is now. What it refuses is logged as well as thrown: a binding that sets the property
    /// drops the exception without a word, on an <see cref="ItemsControl"/> too.
    /// </summary>
    private void OnDataPropertyChanged(AvaloniaProperty property)
    {
        try
        {
            if (property == ItemsSourceProperty)
            {
                OnItemsSourceChanged();
            }
            else
            {
                OnItemTemplateChanged();
            }
        }
        catch (Exception exception)
        {
            Logger.TryGet(LogEventLevel.Error, LogArea.Control)?.Log(this, "[ion-select] {Property}: {Exception}", property.Name, exception);
            throw;
        }
    }

    private void OnItemsSourceChanged()
    {
        // Nothing to take back: a null, from a binding with no data context yet, leaves the app's own options alone.
        var items = ItemsSource;
        if (items is null && !_fromSource)
        {
            return;
        }

        if (!_fromSource && _items.Count > 0)
        {
            throw new InvalidOperationException($"{nameof(Items)} must be empty before {nameof(ItemsSource)} is used.");
        }

        var source = items is null ? null : ItemsSourceView.GetOrCreate(items);
        if (_source is not null)
        {
            _source.CollectionChanged -= OnSourceCollectionChanged;
        }

        _source = source;
        _fromSource = true;
        if (_source is not null)
        {
            _source.CollectionChanged += OnSourceCollectionChanged;
        }

        MakeOptions();
    }

    private void OnItemTemplateChanged()
    {
        if (ItemTemplate is not null && DisplayMemberBinding is not null)
        {
            throw new InvalidOperationException($"{nameof(DisplayMemberBinding)} and {nameof(ItemTemplate)} can't both be set.");
        }

        if (_source is not null)
        {
            MakeOptions();
        }
    }

    /// <summary>An option for every item, in place of those there are.</summary>
    private void MakeOptions()
    {
        _makeAll = true;
        UpdateOptions();
    }

    private AvonicSelectOption MakeOption(object? item)
    {
        if (item is AvonicSelectOption own)
        {
            return own;
        }

        AvonicSelectOption option;
        Control? built = null;
        var failed = true;
        ReportException.Call(this, "[ion-select] ItemTemplate: {Exception}", () =>
        {
            built = ItemTemplate is { } template && template.Match(item) ? template.Build(item) : null;
            failed = false;
        });
        if (failed)
        {
            // It's there to see, and can't be chosen, as what it would have given isn't known. The other items have theirs.
            option = new AvonicSelectOption { Content = TextOf(item), IsEnabled = false };
            option.SetItem(item);
            return option;
        }

        if (built is AvonicSelectOption root)
        {
            option = root;
        }
        else
        {
            option = new AvonicSelectOption { Content = built ?? (object?)TextOf(item) };
            option.SetItem(item);
        }

        // Before it's the select's child, so that its bindings never see the select's own data context.
        option.DataContext = item;
        if (built is null && DisplayMemberBinding is { } text)
        {
            option.Bind(AvonicSelectOption.ContentProperty, text);
        }

        return option;
    }

    /// <summary>The item's <see cref="object.ToString"/>, or nothing if it throws, which is logged.</summary>
    private string? TextOf(object? item)
    {
        string? text = null;
        ReportException.Call(this, "[ion-select] ToString: {Exception}", () => text = item?.ToString());
        return text;
    }

    /// <summary>
    /// The options are compared with what the collection has now, rather than changed as the event says: Avalonia passes a change
    /// made on another thread on later, when the collection may have had more, and one made within a change arrives out of order. The
    /// event only says what to make again though it's the same item: everything for a reset, and an item put in its own place.
    /// </summary>
    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        // A replacement within an update is of places that are about to change: all of them, rather than the wrong one.
        if (e.Action == NotifyCollectionChangedAction.Reset || (_updating && e.Action == NotifyCollectionChangedAction.Replace))
        {
            MakeOptions();
            return;
        }

        if (e is { Action: NotifyCollectionChangedAction.Replace, NewItems: { } items, NewStartingIndex: >= 0 and var start })
        {
            for (var i = 0; i < items.Count && start + i < _made.Count; i++)
            {
                if (IsSame(_made[start + i], items[i]))
                {
                    _made[start + i] = s_old;
                }
            }
        }

        UpdateOptions();
    }

    /// <summary>
    /// <see cref="UpdateOnce"/>, and again if an app's code that it runs, a template or a listener, changed the collection meanwhile.
    /// </summary>
    private void UpdateOptions()
    {
        _updateAgain = true;
        if (_updating)
        {
            return;
        }

        _updating = true;
        ExceptionDispatchInfo? thrown = null;
        while (_updateAgain)
        {
            _updateAgain = false;
            if (_makeAll)
            {
                _makeAll = false;
                _made.Clear();
                _made.AddRange(Enumerable.Repeat(s_old, _items.Count));
            }

            try
            {
                UpdateOnce();
            }
            catch (Exception exception)
            {
                // A listener's, with the change half made: which option is whose isn't known, so the next update makes them all. If
                // the source was changed meanwhile that's now, as nothing else would.
                thrown ??= ExceptionDispatchInfo.Capture(exception);
                _makeAll = true;
                _fromSource &= _source is not null || _items.Count > 0;
            }
        }

        _updating = false;
        thrown?.Throw();
    }

    /// <summary>
    /// Makes the options those of the items there are now: those at the start and the end that are the same stay, and between them an
    /// item that has an option already keeps it, wherever it's moved to.
    /// </summary>
    private void UpdateOnce()
    {
        var items = ReadSource();
        var most = Math.Min(items.Count, _made.Count);
        var start = 0;
        while (start < most && IsSame(items[start], _made[start]))
        {
            start++;
        }

        var end = 0;
        while (end < most - start && IsSame(items[^(end + 1)], _made[^(end + 1)]))
        {
            end++;
        }

        var before = _made.Count - start - end;
        var after = items.Count - start - end;
        if (before == 0 && after == 0)
        {
            _fromSource = _source is not null;
            return;
        }

        var left = _made.Skip(start).Take(before).Zip(_items.Skip(start)).ToList();
        var between = items.GetRange(start, after);
        var options = between.Select(item =>
        {
            var index = left.FindIndex(made => IsSame(made.First, item));
            if (index < 0)
            {
                return MakeOption(item);
            }

            var option = left[index].Second;
            left.RemoveAt(index);
            return option;
        }).ToList();
        ChangeOptions(() =>
        {
            _items.RemoveRange(start, before);
            _items.InsertRange(start, options);
            _made.RemoveRange(start, before);
            _made.InsertRange(start, between);

            // Before anyone hears that they've gone: from then on Items are the app's to write. Not if a listener of this change took the
            // source away: its options go in the next update.
            _fromSource = _source is not null || _updateAgain;
        });
    }

    /// <summary>
    /// The items there are now. By index, as another thread may be changing them, which an enumerator doesn't survive: that change's
    /// own event is still to come, and reads them again.
    /// </summary>
    private List<object?> ReadSource()
    {
        var items = new List<object?>();
        try
        {
            for (var i = 0; i < _source?.Count; i++)
            {
                items.Add(_source[i]);
            }
        }
        catch (ArgumentOutOfRangeException)
        {
            // One was removed between the count and the read.
        }

        return items;
    }

    /// <summary>The same item, not an equal one, which can have another text; of a value type or a string there's no telling.</summary>
    private static bool IsSame(object? one, object? other) =>
        ReferenceEquals(one, other) || (one is ValueType or string && one.Equals(other));

    /// <summary>Changes the options for the source, then reads them once.</summary>
    private void ChangeOptions(Action change)
    {
        _changingOptions = true;
        try
        {
            change();
        }
        finally
        {
            _changingOptions = false;
            OnOptionsChanged();
        }
    }

    /// <summary>The app may not change the options that are made for its source.</summary>
    private void VerifyItemsWritable()
    {
        if (_fromSource && !_changingOptions)
        {
            throw new InvalidOperationException($"{nameof(Items)} can't be changed while {nameof(ItemsSource)} is in use: change that collection instead.");
        }
    }

    /// <summary>
    /// What <see cref="OptionList"/> can't refuse beforehand, as <see cref="AvaloniaList{T}"/> has it not virtual: a move, or an option
    /// set by its index. It's undone, and refused.
    /// </summary>
    private void RefuseItemsChange(NotifyCollectionChangedEventArgs e)
    {
        if (!_fromSource || _changingOptions)
        {
            return;
        }

        var before = _items.ToList();
        var old = e.OldItems!.Cast<AvonicSelectOption>().ToList();
        if (e.Action == NotifyCollectionChangedAction.Replace)
        {
            before.RemoveAt(e.NewStartingIndex);
        }
        else
        {
            before.RemoveAll(old.Contains);
        }

        before.InsertRange(e.OldStartingIndex, old);
        ChangeOptions(() =>
        {
            _items.Clear();
            _items.AddRange(before);
        });
        VerifyItemsWritable();
    }

    /// <summary><see cref="Items"/>, which refuses the app's changes while the select has a source.</summary>
    private sealed class OptionList(AvonicSelect select) : AvaloniaList<AvonicSelectOption>
    {
        public override void Add(AvonicSelectOption item)
        {
            select.VerifyItemsWritable();
            base.Add(item);
        }

        public override void Insert(int index, AvonicSelectOption item)
        {
            select.VerifyItemsWritable();
            base.Insert(index, item);
        }

        // AddRange's too.
        public override void InsertRange(int index, IEnumerable<AvonicSelectOption> items)
        {
            select.VerifyItemsWritable();
            base.InsertRange(index, items);
        }

        public override bool Remove(AvonicSelectOption item)
        {
            select.VerifyItemsWritable();
            return base.Remove(item);
        }

        public override void RemoveAt(int index)
        {
            select.VerifyItemsWritable();
            base.RemoveAt(index);
        }

        // RemoveAll's too.
        public override void RemoveRange(int index, int count)
        {
            select.VerifyItemsWritable();
            base.RemoveRange(index, count);
        }

        public override void Clear()
        {
            select.VerifyItemsWritable();
            base.Clear();
        }
    }
}
