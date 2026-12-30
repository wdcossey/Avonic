# ion-img

Status: done · [#17](https://github.com/wdcossey/Avonic/issues/17) · kept: Ionic deprecates `ion-img` in 9 for the browser's `<img loading="lazy">` ([ADR 0004](../../decisions/0004-keep-what-the-browser-does.md))

`AvonicImg` is a picture that loads only once it's in the viewport, and raises an event when it starts, finishes or fails. It has
no look of its own: it's as wide as its parent and as tall as the picture's aspect ratio makes it. The design and evidence are in
[PLAN.md](PLAN.md), and the comparison with real Ionic is in [COMPARISON.md](COMPARISON.md).

## Reference

Ionic 9.0 deprecates `ion-img`, and plans to remove it in 10: it logs that an app should use a native `<img>` with
`loading="lazy"`. Avonic keeps `AvonicImg` on purpose, as [ADR 0004](../../decisions/0004-keep-what-the-browser-does.md)
decides: Avalonia has no image that does what that `<img>` does, so an Avonic app has nothing to move to. It isn't marked
`[Obsolete]`.

The reference stays Ionic 8's `ion-img`: [PLAN.md](PLAN.md) reads 8.8.19, and [`ref/`](ref/) was rendered with 8.8.1. Ionic
9.0.11's `img.js` differs from 8.8.19's only by the warning and its `@deprecated` tag, and `img.css` is the same, so nothing in
Avonic changes for 9. It isn't moved to the browser's `<img loading="lazy">`, which behaves differently: it raises no
`ionImgWillLoad`, and Chromium starts loading at a distance from the viewport of its own choosing.

```xml
<av:AvonicImg Src="https://example.com/photo.jpg" Alt="The view from the top" IonImgDidLoad="OnLoaded" />
<av:AvonicImg Src="avares://MyApp/Assets/photo.png" Alt="An app's own asset" />

<av:AvonicAvatar>
    <av:AvonicImg Src="https://example.com/face.jpg" Alt="Her picture" />
</av:AvonicAvatar>
```

## API

### Properties

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `alt` | `Alt` (`string?`) | The automation name, and the text shown where there's no picture. An empty one makes it decorative |
| [x] | `src` | `Src` (`string?`) | `http:`, `https:`, `avares:`, `file:`, a `data:` URI in base64, or a file path, relative to the working directory |

### Events

| ✓ | Ionic | Avonic | Notes |
|---|---|---|---|
| [x] | `ionImgWillLoad` | `IonImgWillLoad` | It has come into the viewport, and starts to load `Src` |
| [x] | `ionImgDidLoad` | `IonImgDidLoad` | The picture has loaded, and shows |
| [x] | `ionError` | `IonError` | It couldn't be loaded or decoded |

All three bubble. No methods or slots, as in Ionic.

### Parts

| ✓ | Ionic | Avonic |
|---|---|---|
| [x] | `image` | `PART_Image`, an `ImgNativeImage`, an `Image` whose `Source` the control sets. A type of its own to styles, so an app's style for every `Image` doesn't reach it, as a page's `img` rule doesn't reach into the shadow root; `c\|AvonicImg /template/ c\|ImgNativeImage` does, as `::part(image)`. A plain `Image` in an app's own template still gets the cover, but not the theme's clip |

Where there's no picture, a browser shows something of its own, and the template has it: `PART_Alt`, the alt text after the
broken-image icon, and `PART_Broken`, a box with a border, with the icon, `PART_BrokenIcon`, in it. The control shows which, as
Chromium does: see Behaviours.

### Pseudoclasses

`:in-avatar` and `:in-thumbnail`, when it's the direct child of an `AvonicAvatar` or an `AvonicThumbnail`, which Ionic's
`::slotted(ion-img)` reaches: there it fills the box, covers it, and is cut to its radius. The fill (`VerticalAlignment`) and the
cover (`PART_Image`'s `Stretch`) come from the control at style priority, bound before any style, so an app's plain style for them
wins, as a page's rule beats `::slotted`; a rule with a pseudoclass in the theme would beat it, measured. The cut is a theme rule
on the parts' `Clip`, which beats an app's plain style for it: change the radius through its resource key. `:sized` when it has a size of its own,
a `Height` or an avatar's or a thumbnail's, so that the broken-image box fills it.

### Resource keys

`ion-img` has no variables. In an avatar or a thumbnail it's cut to `Avonic.Avatar.BorderRadius` or
`Avonic.Thumbnail.BorderRadius`. For the broken image, which is the browser's, not Ionic's, Avonic has keys of its own in `Tokens/Img.axaml`:

| Key | md default |
|---|---|
| `Avonic.Img.BrokenImageBrush` | `Avonic.Color.Danger`: the icon |
| `Avonic.Img.BrokenImageBorderBrush` | `Avonic.BackgroundColorStep250`: the box's border, where Chromium's is `rgb(192, 192, 192)` |

The icon's shape is path data in the theme, `Avonic.Img.Md.BrokenImageIcon`, 16 × 16.

### Replacing the broken-image icon

Avonic ships its own drawing and no other artwork for this, so a different icon is the app's to choose. The theme draws
`Avonic.Img.Md.BrokenImageIcon` as a 1 px outline at its own size. A filled icon, drawn on a grid of any size, needs one
style in the app, which beats the theme. For example, ionicons' `alert-circle`, from `node_modules/ionicons/dist/svg/alert-circle.svg`:

```xml
<Style Selector="av|AvonicImg /template/ Path.broken-image"
       xmlns:av="https://github.com/wdcossey/Avonic">
  <Setter Property="Data" Value="M256 48C141.31 48 48 141.31 48 256s93.31 208 208 208 208-93.31 208-208S370.69 48 256 48m0 319.91a20 20 0 1 1 20-20 20 20 0 0 1-20 20m21.72-201.15-5.74 122a16 16 0 0 1-32 0l-5.74-121.94v-.05a21.74 21.74 0 1 1 43.44 0Z" />
  <Setter Property="Fill" Value="{DynamicResource Avonic.Img.BrokenImageBrush}" />
  <Setter Property="Stroke" Value="{x:Null}" />
  <Setter Property="Stretch" Value="Uniform" />
</Style>
```

`Stretch="Uniform"` scales the icon's grid (512 here) into the 16 × 16 space, and the brush keeps it in the danger colour. Any
single-colour icon made of filled paths works the same way, such as Carbon's `no-image` (32 × 32, Apache-2.0); both were
checked in a headless frame. An outline ionicon, such as `alert-circle-outline`, doesn't: its lines are 32-unit strokes on the
512 grid, which a 1 px pen at 16 px can't reproduce, so use its filled variant. It costs the app one global style.

## Behaviours

Everything is listed and measured in [PLAN.md](PLAN.md#behaviours). In short:

- **It loads when it touches the viewport,** with no margin: an image whose top is exactly at the bottom edge loads, one a pixel
  further down waits for a scroll. That's a `ScrollViewer`'s viewport, or any ancestor's that clips. Hidden, it waits until it's
  shown; detached, until it's attached.
- **It loads once.** Once it has started, it watches nothing more.
- **Before the picture comes,** the broken-image icon and the alt text show, in the inherited font and colour, the text from x 16
  as in Chromium; with no `Alt`, nothing, unless it has a size of its own, when the empty box shows. While a first picture
  loads, nothing shows. While another loads, the old one stays.
- **A failure** raises `IonError` and shows the icon and the alt text; with no `Alt`, or an empty one, a box with a grey border
  and the icon in it, the width of the parent and 20 high at the top of a line 24 high, or the size it has. All of it measured in
  Chromium, which shows its own icon in the same places at the same times.
- **A change of `Src`** loads again, with `IonImgWillLoad`, as soon as it's in view. Of two quick changes only the last one's
  picture shows. Set to null, it changes nothing, and the picture stays, as in Ionic.
- **An `IonImgWillLoad` handler that throws** is logged (Avalonia's `Logger`, `Error`), and the picture still loads, as
  `dispatchEvent` reports a listener's exception and returns (#360). An `IonImgDidLoad` or `IonError` handler's is logged too.
- **The picture is read and decoded off the UI thread,** as `decoding="async"` does, and a picture that's replaced is freed.
- **It's decoded at the size it's shown** (#346), in device pixels, which a browser decides by itself: see Extensions. A 4000 ×
  3000 photo in an avatar of 64 at a scaling of 2.625 is 224 × 168, 150 KB, not 48 MB. The picture keeps its own size to the
  layout, so the image is as large, and cover crops the same part, as when it's decoded whole.
- **A page's pictures are freed when it leaves:** nothing of the control's keeps one, so the collector frees each with its
  control, once a frame has let the compositor go of what it drew.
- **A web request says what it is,** with a `User-Agent` and an `Accept` for pictures, as some servers refuse one that doesn't.
  A response over 64 MiB, by its `Content-Length` or as it's read, fails, with `IonError`, rather than taking the app's memory.

## Extensions

Avonic-only additions: Ionic has none of these.

### Decoding at the size shown: `AvonicConfig.ImgDecodeToSize`

On by default (#346). A browser decodes a picture as it chooses, so Ionic has no such setting; Avalonia's `Bitmap` decodes at the
picture's own size unless asked, which for a phone's photos in a list of avatars is an out-of-memory kill. With it on, a picture
is decoded at the size it's shown, through `Bitmap.DecodeToWidth` or `DecodeToHeight`:

- **The size shown** is the control's size times the render scaling, rounded up to a whole pixel, known when the picture starts to
  load, as that waits until it's in view and laid out. On each side: its `Width` or `Height`, if set; or else, if its parent gave
  it a finite size there (an avatar's box, a page's width), that size, which the picture fills, as an `Image` does, whether the
  control stretches or not; or else nothing, a side the picture sizes, as the height of an image as wide as its parent in a page
  that scrolls, unless it has a `MaxHeight` (or `MaxWidth`), which is then the side. Each within its `MinWidth` and `MaxWidth`, or
  height's. With a side unknown, the other gives the scale; with neither, as in a `Canvas`, the picture decodes whole.
- **Which side:** contain (the default) takes the smaller of the two scales, and cover (in an avatar or a thumbnail) and fill the
  larger, so that no side is shown larger than it was decoded. A picture shown at its own size or larger decodes whole.
- **The picture's own size** is read from its header: PNG, JPEG, WebP, GIF and BMP. Any other format Avalonia decodes, such as
  ICO, decodes whole.
- **Shown larger later** (a page that grows, a phone turned on its side, a box that grew while it loaded, a change of fit, a
  window moved to a screen of a larger scaling, or the control back in a tree), a picture decoded smaller is decoded again, from
  the same `Src`, once it's shown more than a quarter larger than it was decoded, and replaces the one shown when it's ready, with
  no event. Up to a quarter, it's drawn a little enlarged; past it, it would look soft. A resize that goes on, a window dragged
  wider, then fetches it again only each time it grows by a quarter, not at each step, which matters where each fetch is a
  download. A decode again that fails leaves the picture shown, is logged as a warning, and isn't tried again until the picture is
  shown a quarter larger than the size that failed; shown smaller, a picture is kept as it is. One that runs when the control
  leaves the tree stops, and it's looked at again when it's back.
- **Off** (`AvonicConfig.ImgDecodeToSize = false`, at start-up), every picture decodes whole, as before. It's read when each
  picture starts to load and when one is decoded again.

## Known gaps and deliberate differences

- **The broken-image icon is Avonic's own drawing:** a square with a cross, in the danger colour, standing in for Chromium's
  artwork, which isn't Ionic's and can't be shipped. Restyle it through the keys above.
- **SVG doesn't load,** and raises `IonError`: Avalonia's `Bitmap` doesn't decode it.
- **No cache:** the same URL in two images is fetched twice, where a browser's cache fetches it once.
- **A relative path is a file,** relative to the working directory. Use `avares://` for an app's own asset.
- **An `http(s)` response over 64 MiB fails,** where a browser has no limit.
- **Decoding at the size shown doesn't count transforms:** a picture in a `RenderTransform` that scales it up is drawn enlarged.
  Turn `AvonicConfig.ImgDecodeToSize` off for an app that zooms its pictures.

All of them, with their measurements, are in [PLAN.md](PLAN.md#deliberate-differences).
