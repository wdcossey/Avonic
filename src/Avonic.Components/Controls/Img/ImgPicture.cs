using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Avonic.Components.Controls;

/// <summary>
/// A picture <see cref="AvonicImg"/> shows: the <see cref="Bitmap"/> as decoded, which may be smaller than the picture (#346), and
/// the picture's own size, which is what it gives the layout, as an <c>&lt;img&gt;</c>'s intrinsic size is the picture's however
/// the browser decodes it. So an image is as large, and as tall for its width, whatever it was decoded at, and a part of it that
/// cover crops is the same part.
/// </summary>
internal sealed class ImgPicture : IImage, IDisposable
{
    /// <summary>A picture decoded whole: its own size is the bitmap's.</summary>
    public ImgPicture(Bitmap bitmap)
        : this(bitmap, bitmap.PixelSize)
    {
    }

    /// <summary>A picture of <paramref name="intrinsic"/> pixels, decoded as <paramref name="bitmap"/>.</summary>
    public ImgPicture(Bitmap bitmap, PixelSize intrinsic)
    {
        Bitmap = bitmap;
        Intrinsic = intrinsic;
    }

    /// <summary>The picture as decoded.</summary>
    public Bitmap Bitmap { get; }

    /// <summary>The picture's own size, in pixels, from its header.</summary>
    public PixelSize Intrinsic { get; }

    /// <summary>Whether it was decoded smaller than its own size.</summary>
    public bool IsReduced => Bitmap.PixelSize.Width < Intrinsic.Width || Bitmap.PixelSize.Height < Intrinsic.Height;

    /// <summary>
    /// The scale it was decoded at, which a later size is compared with: the larger of its two sides', as it's decoded to one
    /// side, and the other is that, cut to a whole pixel.
    /// </summary>
    public double DecodedScale => Math.Max(
        (double)Bitmap.PixelSize.Width / Intrinsic.Width,
        (double)Bitmap.PixelSize.Height / Intrinsic.Height);

    /// <summary>The picture's own size, at the bitmap's dpi, as the whole bitmap's would be.</summary>
    public Size Size => Intrinsic.ToSizeWithDpi(Bitmap.Dpi);

    /// <inheritdoc/>
    public void Draw(DrawingContext context, Rect sourceRect, Rect destRect)
    {
        // The source is in the picture's own units: in the bitmap's, it's that much smaller
        var size = Size;
        var decoded = Bitmap.Size;
        var x = size.Width > 0 ? decoded.Width / size.Width : 1;
        var y = size.Height > 0 ? decoded.Height / size.Height : 1;
        context.DrawImage(Bitmap, new Rect(sourceRect.X * x, sourceRect.Y * y, sourceRect.Width * x, sourceRect.Height * y), destRect);
    }

    /// <summary>Frees the bitmap.</summary>
    public void Dispose() => Bitmap.Dispose();
}
