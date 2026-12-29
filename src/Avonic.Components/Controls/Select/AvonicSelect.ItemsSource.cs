using System.Collections;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Logging;
using Avalonia.Metadata;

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
    /// Reads what one of the three properties is now. What it throws, its own refusals and an app's template's exception, is logged
    /// too: set through a binding, Avalonia's drops an exception without a word, an <see cref="ItemsControl"/>'s as well.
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
        if (items is null && _source is null)
        {
            return;
        }

        if (_source is null && _items.Count > 0)
        {
            throw new InvalidOperationException($"{nameof(Items)} must be empty before {nameof(ItemsSource)} is used.");
        }

        var source = items is null ? null : ItemsSourceView.GetOrCreate(items);
        if (_source is not null)
        {
            _source.CollectionChanged -= OnSourceCollectionChanged;
        }

        _source = source;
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

    /// <summary>An option for every item, in place of those there are. None if the template throws, rather than another source's.</summary>
    private void MakeOptions() => ChangeOptions(() =>
    {
        _items.Clear();
        if (_source is not null)
        {
            _items.AddRange(_source.Select(MakeOption).ToList());
        }
    });

    private AvonicSelectOption MakeOption(object? item)
    {
        if (item is AvonicSelectOption own)
        {
            return own;
        }

        var built = ItemTemplate is { } template && template.Match(item) ? template.Build(item) : null;
        if (built is not AvonicSelectOption option)
        {
            option = new AvonicSelectOption { Content = built ?? (object?)item?.ToString() };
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

    /// <summary>
    /// The change the collection says, on the options alone that it's about. One that doesn't add up to what the collection has now,
    /// as a change made on another thread that Avalonia passes on later, or a change from within a change, makes them all again.
    /// </summary>
    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var count = _items.Count;
        var now = _source!.Count;
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add
                when e.NewItems is { } added && Within(e.NewStartingIndex, 0) && count + added.Count == now:
                var more = added.Cast<object?>().Select(MakeOption).ToList();
                ChangeOptions(() => _items.InsertRange(e.NewStartingIndex, more));
                break;

            case NotifyCollectionChangedAction.Remove
                when e.OldItems is { } removed && Within(e.OldStartingIndex, removed.Count) && count - removed.Count == now:
                ChangeOptions(() => _items.RemoveRange(e.OldStartingIndex, removed.Count));
                break;

            case NotifyCollectionChangedAction.Replace
                when e.NewItems is { } others && others.Count == e.OldItems?.Count && Within(e.NewStartingIndex, others.Count) && count == now:
                var replaced = others.Cast<object?>().Select(MakeOption).ToList();
                ChangeOptions(() =>
                {
                    for (var i = 0; i < replaced.Count; i++)
                    {
                        _items[e.NewStartingIndex + i] = replaced[i];
                    }
                });
                break;

            // Of one: collections don't agree on what the new index of several is.
            case NotifyCollectionChangedAction.Move
                when e.OldItems is { Count: 1 } && Within(e.OldStartingIndex, 1) && Within(e.NewStartingIndex, 1) && count == now:
                ChangeOptions(() => _items.Move(e.OldStartingIndex, e.NewStartingIndex));
                break;

            default:
                MakeOptions();
                break;
        }

        bool Within(int index, int length) => index >= 0 && index + length <= count;
    }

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
        if (_source is not null && !_changingOptions)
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
        if (_source is null || _changingOptions)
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
