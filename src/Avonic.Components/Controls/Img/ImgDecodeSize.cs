using Avalonia;
using Avalonia.Media;

namespace Avonic.Components.Controls;

/// <summary>
/// The box an <see cref="AvonicImg"/> shows its picture in, in device pixels, and the picture's fit, for decoding it at the size
/// shown (#346, <see cref="AvonicConfig.ImgDecodeToSize"/>). A side of 0 is one the picture sizes itself, as the height of an
/// image as wide as its parent is: the scale then comes from the other side, and with neither, the picture decodes whole.
/// </summary>
/// <param name="Width">The box's width in device pixels, or 0 where the picture sizes it.</param>
/// <param name="Height">The box's height in device pixels, or 0 where the picture sizes it.</param>
/// <param name="Fit">The picture's <c>object-fit</c>, <see cref="Avalonia.Controls.Image.Stretch"/>.</param>
internal readonly record struct ImgDecodeSize(int Width, int Height, Stretch Fit)
{
    /// <summary>No box: the picture decodes whole.</summary>
    public static ImgDecodeSize Whole => default;

    /// <summary>
    /// The scale <paramref name="picture"/> is shown at in this box, at most 1, as <see cref="Avalonia.Controls.Image"/> works it
    /// out: on one known side, that side's; on two, contain's smaller, and cover's and fill's larger, so that neither side is shown
    /// larger than it was decoded. <see cref="Stretch.None"/> shows the picture at its own size.
    /// </summary>
    /// <param name="picture">The picture's own size, in pixels.</param>
    /// <param name="byWidth">Whether the width gives the scale, so the picture is decoded to a width rather than a height.</param>
    public double ScaleFor(PixelSize picture, out bool byWidth)
    {
        byWidth = true;
        if (picture.Width <= 0 || picture.Height <= 0 || Fit == Stretch.None || (Width <= 0 && Height <= 0))
        {
            return 1;
        }

        var x = (double)Width / picture.Width;
        var y = (double)Height / picture.Height;
        if (Height <= 0)
        {
            byWidth = true;
        }
        else if (Width <= 0)
        {
            byWidth = false;
        }
        else
        {
            byWidth = Fit == Stretch.Uniform ? x <= y : x >= y;
        }

        return Math.Min(1, byWidth ? x : y);
    }
}
