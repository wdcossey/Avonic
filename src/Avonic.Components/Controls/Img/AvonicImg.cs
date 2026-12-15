using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Logging;
using Avalonia.Media;
using Avonic.Components.Behaviors;

namespace Avonic.Components.Controls;

/// <summary>
/// Ionic <c>ion-img</c>: a picture that loads only once it's in the viewport, and says when it starts, finishes or fails. It
/// has no look of its own: as wide as its parent, as tall as the picture's aspect ratio, contained. See
/// <c>docs/components/ion-img/README.md</c>.
/// </summary>
/// <remarks>
/// Ionic's <c>IntersectionObserver</c> is <see cref="Layoutable.EffectiveViewportChanged"/>, which the control listens to only
/// while it waits to load, as Ionic observes only then. Its viewport is the window's, clipped by every ancestor that clips and
/// moved by a scroll, and an edge counts, as <c>isIntersecting</c> counts one.
/// </remarks>
[TemplatePart("PART_Image", typeof(Image))]
[TemplatePart("PART_Alt", typeof(Control))]
[TemplatePart("PART_Broken", typeof(Control))]
[TemplatePart("PART_BrokenIcon", typeof(Control))]
[PseudoClasses(":in-avatar", ":in-thumbnail", ":sized")]
public class AvonicImg : TemplatedControl
{
    // ── Properties ───────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>alt</c>.</summary>
    public static readonly StyledProperty<string?> AltProperty =
        AvaloniaProperty.Register<AvonicImg, string?>(nameof(Alt));

    /// <summary>Ionic <c>src</c>.</summary>
    public static readonly StyledProperty<string?> SrcProperty =
        AvaloniaProperty.Register<AvonicImg, string?>(nameof(Src));

    /// <summary>
    /// The text that describes the picture: its automation name, and what shows where there's no picture, before it loads or
    /// when it fails, as a browser shows <c>alt</c>.
    /// </summary>
    public string? Alt
    {
        get => GetValue(AltProperty);
        set => SetValue(AltProperty, value);
    }

    /// <summary>
    /// The picture's URL: <c>http:</c>, <c>https:</c>, <c>avares:</c>, <c>file:</c>, a <c>data:</c> URI in base64, or a file
    /// path. It loads once the control is in the viewport. Set to null, it changes nothing, as in Ionic.
    /// </summary>
    public string? Src
    {
        get => GetValue(SrcProperty);
        set => SetValue(SrcProperty, value);
    }

    // ── Events ───────────────────────────────────────────────────────────────────────────────

    /// <summary>Ionic <c>ionImgWillLoad</c>: the control has come into the viewport, and starts to load <see cref="Src"/>.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonImgWillLoadEvent =
        RoutedEvent.Register<AvonicImg, RoutedEventArgs>(nameof(IonImgWillLoad), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionImgDidLoad</c>: the picture has loaded, and shows.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonImgDidLoadEvent =
        RoutedEvent.Register<AvonicImg, RoutedEventArgs>(nameof(IonImgDidLoad), RoutingStrategies.Bubble);

    /// <summary>Ionic <c>ionError</c>: the picture couldn't be loaded or decoded.</summary>
    public static readonly RoutedEvent<RoutedEventArgs> IonErrorEvent =
        RoutedEvent.Register<AvonicImg, RoutedEventArgs>(nameof(IonError), RoutingStrategies.Bubble);

    /// <summary>Emitted when the img src has been set.</summary>
    /// <remarks>
    /// When the control has come into the viewport, and starts to load <see cref="Src"/>.
    /// </remarks>
    public event EventHandler<RoutedEventArgs>? IonImgWillLoad
    {
        add => AddHandler(IonImgWillLoadEvent, value);
        remove => RemoveHandler(IonImgWillLoadEvent, value);
    }

    /// <summary>Emitted when the image has finished loading.</summary>
    public event EventHandler<RoutedEventArgs>? IonImgDidLoad
    {
        add => AddHandler(IonImgDidLoadEvent, value);
        remove => RemoveHandler(IonImgDidLoadEvent, value);
    }

    /// <summary>Emitted when the img fails to load.</summary>
    public event EventHandler<RoutedEventArgs>? IonError
    {
        add => AddHandler(IonErrorEvent, value);
        remove => RemoveHandler(IonErrorEvent, value);
    }

    /// <summary>
    /// What fetches and decodes a <see cref="Src"/>, at the size the box shows it: <see cref="ImgLoader"/>. Tests replace it with
    /// one they finish themselves, so that none needs the network. It's called on the UI thread, and its result comes back to it.
    /// </summary>
    internal static Func<string, ImgDecodeSize, CancellationToken, Task<ImgPicture>> Loader { get; set; } = ImgLoader.LoadAsync;

    /// <summary>
    /// How much larger than it was decoded a picture decoded smaller may come to be shown before it's decoded again, at the new
    /// size (#346): a quarter. Below it, the picture is drawn a little enlarged, which shows little; above it, it would look soft.
    /// A continuous resize, a window dragged wider, then fetches it again at most once each time it grows by a quarter, not at
    /// each step, which matters where each fetch is a download.
    /// </summary>
    internal const double DecodeAgainRatio = 1.25;

    static AvonicImg()
    {
        // display: block, height auto: at the top of a taller box, as a block is. As a default, not a theme value, so that an
        // item's flex row still centres it, and an avatar's fill can set it.
        VerticalAlignmentProperty.OverrideDefaultValue<AvonicImg>(VerticalAlignment.Top);
    }

    /// <summary>Initializes a new instance of the <see cref="AvonicImg"/> class.</summary>
    public AvonicImg()
    {
        _hiddenChain = new HiddenChainWatcher(RequestCheck);

        // ::slotted(ion-img) { height: 100% } in an avatar or a thumbnail, at style priority, bound before any style reaches the
        // control, so that an app's style for it wins, as a page's rule beats ::slotted. A rule with a pseudoclass in the theme
        // would beat an app's plain style: measured.
        Bind(VerticalAlignmentProperty, _fill, BindingPriority.Style);
    }

    // ── State ────────────────────────────────────────────────────────────────────────────────

    private Image? _image;
    private readonly StyleValue<VerticalAlignment> _fill = new();
    private readonly StyleValue<Stretch> _plainFit = new();
    private IDisposable? _plainImageFit;
    private Control? _alt;
    private Control? _broken;
    private Control? _brokenIcon;
    private bool _attached;
    private bool _didLoad;

    /// <summary>Ionic's <c>io</c>: whether it's waiting to come into the viewport.</summary>
    private bool _watching;
    private Rect? _viewport;

    /// <summary>
    /// <c>display: none</c> never intersects, and showing it moves nothing, so the viewport raises nothing: this watches the
    /// chain, and checks again after the layout that follows.
    /// </summary>
    private readonly HiddenChainWatcher _hiddenChain;

    /// <summary>Whether it waits for something hidden in its chain to show.</summary>
    internal bool IsWaitingUntilShown => _hiddenChain.IsWaiting;
    private bool _checkAfterLayout;
    private bool _inCallback;

    /// <summary>The picture shown, which stays while another loads, as an <c>&lt;img&gt;</c>'s does.</summary>
    private ImgPicture? _picture;

    /// <summary>The <see cref="Src"/> the picture shown came from, which a decode at a larger size reads again.</summary>
    private string? _pictureSrc;
    private bool _loading;

    /// <summary>A decode of the picture shown at a larger size, and the scale it asked for, while it runs.</summary>
    private CancellationTokenSource? _decodeAgain;
    private double _decodeAgainScale;
    private bool _decodeAgainAfterLayout;
    private double _decodeAgainFailedScale;
    private TopLevel? _scalingSource;

    /// <summary>The last load failed, so a browser shows its broken image.</summary>
    private bool _failed;
    private int _generation;
    private CancellationTokenSource? _cancel;

    /// <summary>Whether it's waiting to come into the viewport. Once it has, it watches nothing.</summary>
    internal bool IsWatching => _watching;

    /// <summary>The picture shown, if any.</summary>
    internal ImgPicture? Picture => _picture;

    /// <summary>A direct child of an avatar or a thumbnail, which <c>::slotted(ion-img)</c> reaches.</summary>
    private bool InSlot => PseudoClasses.Contains(":in-avatar") || PseudoClasses.Contains(":in-thumbnail");

    // ── Lifecycle ────────────────────────────────────────────────────────────────────────────

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);
        _plainImageFit?.Dispose();
        _plainImageFit = null;
        if (_image is not null)
        {
            _image.PropertyChanged -= OnImagePropertyChanged;
        }

        _image = e.NameScope.Find<Image>("PART_Image");
        if (_image is not null)
        {
            _image.PropertyChanged += OnImagePropertyChanged;
        }

        // A plain Image in an app's own template gets the fit bound now, after its styles, which then lose to it.
        if (_image is not null and not ImgNativeImage)
        {
            _plainImageFit = _image.Bind(Image.StretchProperty, _plainFit, BindingPriority.Style);
        }

        _alt = e.NameScope.Find<Control>("PART_Alt");
        _broken = e.NameScope.Find<Control>("PART_Broken");
        _brokenIcon = e.NameScope.Find<Control>("PART_BrokenIcon");
        UpdateParts();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _attached = true;

        // ::slotted(ion-img) in an avatar or a thumbnail: a direct child, which is the logical parent here. Cover fills the box by
        // itself, but where there's no picture, height: 100% is the control stretching to the box, which the broken-image box needs.
        PseudoClasses.Set(":in-avatar", Parent is AvonicAvatar);
        PseudoClasses.Set(":in-thumbnail", Parent is AvonicThumbnail);
        _fill.SetWhen(InSlot, VerticalAlignment.Stretch);
        UpdateParts();

        if (!_didLoad)
        {
            // componentDidLoad, once. Until then, Stencil calls no watcher. An observer that kept watching while it was away
            // hears again at the layout that attaching it causes.
            _didLoad = true;
            AddIO();
        }
        else if (_picture is { IsReduced: true })
        {
            // Back in a tree, perhaps another window's, at a size and a scaling that may be larger
            DecodeAgainAfterLayout();
        }

        // A window moved to a screen of a larger scaling shows the picture in more pixels, at the same size
        _scalingSource = TopLevel.GetTopLevel(this);
        if (_scalingSource is not null)
        {
            _scalingSource.ScalingChanged += OnScalingChanged;
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _attached = false;
        _viewport = null;
        _hiddenChain.Dispose();
        StopCheckAfterLayout();

        // Not a fetch of Ionic's, which goes on (#362), but Avonic's own: nothing is raised for it, and it's looked at again on attach
        CancelDecodeAgain();
        StopDecodeAgainAfterLayout();
        if (_scalingSource is not null)
        {
            _scalingSource.ScalingChanged -= OnScalingChanged;
            _scalingSource = null;
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SrcProperty && _didLoad)
        {
            // srcChanged
            AddIO();
        }
        else if (change.Property == AltProperty || change.Property == HeightProperty)
        {
            UpdateParts();
        }
    }

    /// <inheritdoc/>
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        // A box that grows into the viewport intersects with no change of viewport. The size comes in the arrange, before the
        // pass raises the viewport, which may also have moved, so check after the pass.
        if (_watching)
        {
            CheckAfterLayout();
        }
        else
        {
            DecodeAgainIfShownLarger();
        }
    }

    // ── The observer ─────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>addIO</c>: with no <see cref="Src"/> it does nothing, not even stop an observer that's waiting, as in Ionic. Otherwise it
    /// watches again, from scratch.
    /// </summary>
    private void AddIO()
    {
        if (Src is null)
        {
            return;
        }

        RemoveIO();
        _watching = true;
        _viewport = null;
        EffectiveViewportChanged += OnEffectiveViewportChanged;
        RequestCheck();
    }

    /// <summary><c>removeIO</c>.</summary>
    private void RemoveIO()
    {
        if (!_watching)
        {
            return;
        }

        _watching = false;
        EffectiveViewportChanged -= OnEffectiveViewportChanged;
        _hiddenChain.Dispose();
        StopCheckAfterLayout();
    }

    /// <summary>
    /// An observer's first callback comes in the next frame whatever happens, but a new listener hears nothing until a layout
    /// pass, and nothing asks for one. So this asks for an arrange, and checks after it.
    /// </summary>
    private void RequestCheck()
    {
        if (!_attached)
        {
            return;
        }

        CheckAfterLayout();
        InvalidateArrange();
    }

    private void CheckAfterLayout()
    {
        if (!_checkAfterLayout)
        {
            _checkAfterLayout = true;
            LayoutUpdated += OnLayoutUpdated;
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        StopCheckAfterLayout();
        Check();
    }

    private void StopCheckAfterLayout()
    {
        if (_checkAfterLayout)
        {
            _checkAfterLayout = false;
            LayoutUpdated -= OnLayoutUpdated;
        }
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        _viewport = e.EffectiveViewport;
        Check();
    }

    /// <summary>
    /// The observer's callback: if it intersects now, <c>load()</c> and <c>removeIO()</c>, in that order, as Ionic has them. So a
    /// <see cref="Src"/> set by an <see cref="IonImgWillLoad"/> handler starts a watch that <c>removeIO()</c> then ends, and only
    /// the first loads, as measured in Chromium. A layout that a handler causes doesn't come back in here, as no observer calls
    /// back during its own callback.
    /// </summary>
    private void Check()
    {
        if (_inCallback || !_watching || !_attached || _viewport is not { } viewport)
        {
            return;
        }

        if (!IsEffectivelyVisible)
        {
            // display: none never intersects. Showing it moves nothing, so the viewport raises nothing: watch the chain.
            _hiddenChain.Watch(this);
            return;
        }

        if (Intersects(viewport, Bounds.Size))
        {
            _inCallback = true;
            try
            {
                Load();
            }
            finally
            {
                _inCallback = false;
            }

            RemoveIO();
        }
    }

    /// <summary>
    /// <c>isIntersecting</c>: the box and the viewport touch, an edge included, as a box of no height in view intersects. A
    /// viewport clipped away entirely is a rect of no size at the clipping ancestor's origin, so one of no width and no height
    /// intersects nothing, where Chromium's clip of no area in view still has a width.
    /// </summary>
    internal static bool Intersects(Rect viewport, Size size) =>
        (viewport.Width > 0 || viewport.Height > 0)
        && viewport.X <= size.Width && viewport.Right >= 0
        && viewport.Y <= size.Height && viewport.Bottom >= 0;

    // ── Loading ──────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// <c>load()</c>: <c>loadSrc = src</c> and <c>ionImgWillLoad</c>. The <c>&lt;img&gt;</c> then fetches it, and an older fetch's
    /// result is dropped. A null <see cref="Src"/> by now, from an observer that was still waiting, takes the picture away and
    /// raises nothing more, as an <c>&lt;img&gt;</c> without <c>src</c> does.
    /// </summary>
    private void Load()
    {
        // The generation first: a cancelled fetch can carry on at once, inside Cancel, and must find itself superseded
        var src = Src;
        var generation = ++_generation;
        CancelFetch();
        CancelDecodeAgain();
        _decodeAgainFailedScale = 0;

        if (src is null)
        {
            Show(null);
        }

        _loading = src is not null;
        _failed = false;
        UpdateParts();

        // A handler's exception is logged, as emit() reports it, and the <img> still fetches loadSrc (#360)
        ReportException.Raise(this, new RoutedEventArgs(IonImgWillLoadEvent, this));

        // After the event, as a fetch can finish at once. A src a handler sets doesn't start one: see Check.
        if (src is not null && generation == _generation)
        {
            _cancel = new CancellationTokenSource();
            _ = FetchAsync(src, DecodeSize(), generation, _cancel.Token);
        }
    }

    private async Task FetchAsync(string src, ImgDecodeSize size, int generation, CancellationToken cancellationToken)
    {
        ImgPicture? picture = null;
        try
        {
            picture = await Loader(src, size, cancellationToken);
        }
        catch (Exception) when (generation == _generation)
        {
            // Anything that fails is onError: a missing file, a 404, bytes that aren't a picture
        }
        catch (Exception)
        {
            // A newer src has taken over, and this one's result doesn't matter
            return;
        }

        if (generation != _generation)
        {
            picture?.Dispose();
            return;
        }

        _loading = false;
        _failed = picture is null;
        _cancel?.Dispose();
        _cancel = null;
        _pictureSrc = src;
        Show(picture);

        // The box may have grown while it loaded, when a resize isn't looked at
        if (picture is { IsReduced: true })
        {
            DecodeAgainAfterLayout();
        }

        // Logged, as emit() reports it, rather than lost in this task, which nobody awaits (#360)
        ReportException.Raise(this, new RoutedEventArgs(picture is null ? IonErrorEvent : IonImgDidLoadEvent, this));
    }

    private void CancelFetch()
    {
        var cancel = _cancel;
        _cancel = null;
        cancel?.Cancel();
        cancel?.Dispose();
    }

    /// <summary>Shows a picture, or none, and frees the one it replaces, which nothing else holds.</summary>
    private void Show(ImgPicture? picture)
    {
        var old = _picture;
        _picture = picture;
        UpdateParts();
        if (old is not null && !ReferenceEquals(old, picture))
        {
            old.Dispose();
        }
    }

    // ── Decoding at the size shown (#346) ────────────────────────────────────────────────────

    /// <summary>
    /// The box the picture is shown in, in device pixels, with its fit, so that it's decoded at that size: the control's size times
    /// the render scaling, which a load knows, as it starts only once the control is in view and laid out. On each side, that's
    /// its <see cref="Layoutable.Width"/> or <see cref="Layoutable.Height"/> if it has one; or else, if its parent gave it a finite
    /// size there, that size, which the picture fills, as an <see cref="Image"/> does, whether the control stretches or not; or
    /// else its maximum, if finite, the largest it can be shown there; or else 0, a side the picture sizes, as the height of an image
    /// as wide as its parent in a page that scrolls. Each within its minimum and maximum, as the layout keeps it. With neither side, or with <see cref="AvonicConfig.ImgDecodeToSize"/> off, the
    /// picture decodes whole.
    /// </summary>
    /// <remarks>
    /// Not its arranged size: before the picture comes, that's the alt text's, or a slot that the picture may then widen, as in a
    /// column whose width is its widest child's. What it was given is what the picture can fill, so it's never shown larger.
    /// </remarks>
    internal ImgDecodeSize DecodeSize()
    {
        if (!AvonicConfig.ImgDecodeToSize || _image is null)
        {
            return ImgDecodeSize.Whole;
        }

        var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        var available = LayoutInformation.GetPreviousMeasureConstraint(this);
        var margin = Margin;
        var width = Side(Width, MinWidth, MaxWidth, available?.Width - margin.Left - margin.Right);
        var height = Side(Height, MinHeight, MaxHeight, available?.Height - margin.Top - margin.Bottom);
        return width == 0 && height == 0 ? ImgDecodeSize.Whole : new ImgDecodeSize(width, height, _image.Stretch);

        int Side(double own, double min, double max, double? given)
        {
            // With neither, a finite maximum is as large as the picture can be shown there
            var side = !double.IsNaN(own) ? own : given is { } finite && double.IsFinite(finite) ? finite : max;
            if (!double.IsFinite(side))
            {
                return 0;
            }

            // A device pixel's worth of rounding in the layout isn't a pixel more
            side = Math.Max(min, Math.Min(max, side));
            return side > 0 && double.IsFinite(side) ? (int)Math.Ceiling(Math.Round(side * scaling, 2)) : 0;
        }
    }

    /// <summary>A change of the picture's fit shows it at another scale, with no change of size.</summary>
    private void OnImagePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Image.StretchProperty && _attached && _picture is { IsReduced: true })
        {
            DecodeAgainAfterLayout();
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e)
    {
        if (_picture is { IsReduced: true })
        {
            DecodeAgainAfterLayout();
        }
    }

    private void DecodeAgainAfterLayout()
    {
        if (!_decodeAgainAfterLayout && _attached)
        {
            _decodeAgainAfterLayout = true;
            LayoutUpdated += OnLayoutUpdatedDecodeAgain;
            InvalidateArrange();
        }
    }

    private void OnLayoutUpdatedDecodeAgain(object? sender, EventArgs e)
    {
        StopDecodeAgainAfterLayout();
        DecodeAgainIfShownLarger();
    }

    private void StopDecodeAgainAfterLayout()
    {
        if (_decodeAgainAfterLayout)
        {
            _decodeAgainAfterLayout = false;
            LayoutUpdated -= OnLayoutUpdatedDecodeAgain;
        }
    }

    /// <summary>
    /// A later resize: a picture decoded smaller that's now shown more than <see cref="DecodeAgainRatio"/> larger than it was
    /// decoded at is decoded again at the new size, from the same <see cref="Src"/>, and replaces the one shown when it's ready,
    /// with no event, as a browser's own decoding raises none. One that fails leaves the picture shown. Shown smaller, it's kept.
    /// A new load, by a change of <see cref="Src"/>, drops it.
    /// </summary>
    private void DecodeAgainIfShownLarger()
    {
        if (_picture is not { IsReduced: true } picture || _loading || !_attached || _pictureSrc is not { } src
            || (Src is not null && Src != src))
        {
            return;
        }

        var size = DecodeSize();
        var scale = size.ScaleFor(picture.Intrinsic, out _);
        // Against the decode that runs, if one does; and not again at a scale that failed, until a quarter larger again, so that
        // a server that's gone isn't asked at each step of a resize
        var decoded = Math.Max(_decodeAgain is null ? picture.DecodedScale : _decodeAgainScale, _decodeAgainFailedScale);
        if (scale <= decoded * DecodeAgainRatio)
        {
            return;
        }

        CancelDecodeAgain();
        var cancel = _decodeAgain = new CancellationTokenSource();
        _decodeAgainScale = scale;
        _ = DecodeAgainAsync(src, size, _generation, cancel);
    }

    private async Task DecodeAgainAsync(string src, ImgDecodeSize size, int generation, CancellationTokenSource cancel)
    {
        ImgPicture? picture;
        Exception? failure = null;
        try
        {
            picture = await Loader(src, size, cancel.Token);
        }
        catch (Exception exception)
        {
            picture = null;
            failure = exception;
        }

        if (generation != _generation || !ReferenceEquals(cancel, _decodeAgain))
        {
            picture?.Dispose();
            return;
        }

        _decodeAgain = null;
        cancel.Dispose();
        if (picture is not null)
        {
            Show(picture);
        }
        else if (failure is not OperationCanceledException)
        {
            // The picture shown stays, and nothing is raised: the load it came from succeeded. Logged, so that a picture that
            // stays soft says why, and remembered, so that it isn't asked for again at once
            _decodeAgainFailedScale = _decodeAgainScale;
            Logger.TryGet(LogEventLevel.Warning, LogArea.Control)?.Log(this, "Decoding {Src} again at a larger size failed: {Exception}", src, failure);
        }
    }

    private void CancelDecodeAgain()
    {
        var cancel = _decodeAgain;
        _decodeAgain = null;
        cancel?.Cancel();
        cancel?.Dispose();
    }

    /// <summary>
    /// The picture, or, where there's none and none is loading, what Chromium shows for an <c>&lt;img&gt;</c>, measured: nothing
    /// while a first picture loads, and the old one while another does. With no picture:
    /// <list type="bullet">
    /// <item>An alt text: the broken-image icon, then the text, whether it failed or has no <c>src</c> yet.</item>
    /// <item>No alt text, or an empty one, and it failed: a box with a border, and the icon in it.</item>
    /// <item>No alt text, no <c>src</c> yet, and a size of its own: the box, with no icon. Without a size, nothing.</item>
    /// </list>
    /// </summary>
    private void UpdateParts()
    {
        // A size of its own: a Height, or an avatar's or a thumbnail's, which height: 100% fills
        var sized = !double.IsNaN(Height) || InSlot;
        PseudoClasses.Set(":sized", sized);

        if (_image is not null)
        {
            _image.Source = _picture;
            _image.IsVisible = _picture is not null;

            // object-fit: cover, which UniformToFill is, cropped from the middle.
            ((_image as ImgNativeImage)?.Fit ?? _plainFit).SetWhen(InSlot, Stretch.UniformToFill);
        }

        var none = _picture is null && !_loading;
        var alt = !string.IsNullOrEmpty(Alt);
        if (_alt is not null)
        {
            _alt.IsVisible = none && alt;
        }

        if (_broken is not null)
        {
            _broken.IsVisible = none && !alt && (_failed || sized);
        }

        if (_brokenIcon is not null)
        {
            _brokenIcon.IsVisible = _failed;
        }
    }

    // ── Automation ───────────────────────────────────────────────────────────────────────────

    /// <summary>An <c>&lt;img&gt;</c>: an image named by its <c>alt</c>. An empty <c>alt</c> makes it decorative, out of the tree.</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new ImgAutomationPeer(this);

    private sealed class ImgAutomationPeer(AvonicImg owner) : ControlAutomationPeer(owner)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

        protected override string? GetNameCore() => owner.Alt is { Length: > 0 } alt ? alt : base.GetNameCore();

        protected override bool IsControlElementCore() => owner.Alt != string.Empty;

        protected override bool IsContentElementCore() => owner.Alt != string.Empty;
    }
}
