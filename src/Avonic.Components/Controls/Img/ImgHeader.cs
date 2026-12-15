using System.Buffers.Binary;
using Avalonia;

namespace Avonic.Components.Controls;

/// <summary>
/// A picture's own size, read from its header without decoding it, so that <see cref="ImgLoader"/> knows which side to decode it
/// to, and the picture keeps its own size to the layout when it's decoded smaller (#346). PNG, JPEG, WebP, GIF and BMP, the
/// formats Avalonia decodes everywhere; anything else, or a header it can't read, isn't known, and the picture decodes whole.
/// </summary>
/// <remarks>
/// The size is the one stored, as Avalonia's decoder gives it: neither applies a JPEG's EXIF orientation.
/// </remarks>
internal static class ImgHeader
{
    /// <summary>Reads the picture's size from the start of <paramref name="bytes"/>.</summary>
    public static bool TryReadSize(ReadOnlySpan<byte> bytes, out PixelSize size)
    {
        size = default;
        var (width, height) =
            Png(bytes) ?? Jpeg(bytes) ?? WebP(bytes) ?? Gif(bytes) ?? Bmp(bytes) ?? (0, 0);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        size = new PixelSize(width, height);
        return true;
    }

    private static ReadOnlySpan<byte> PngSignature => [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0d, 0x0a, 0x1a, 0x0a];

    private static (int, int)? Png(ReadOnlySpan<byte> b) =>
        b.Length >= 24 && b[..8].SequenceEqual(PngSignature) && b.Slice(12, 4).SequenceEqual("IHDR"u8)
            ? (BinaryPrimitives.ReadInt32BigEndian(b[16..]), BinaryPrimitives.ReadInt32BigEndian(b[20..]))
            : null;

    private static (int, int)? Gif(ReadOnlySpan<byte> b) =>
        b.Length >= 10 && (b[..6].SequenceEqual("GIF87a"u8) || b[..6].SequenceEqual("GIF89a"u8))
            ? (BinaryPrimitives.ReadUInt16LittleEndian(b[6..]), BinaryPrimitives.ReadUInt16LittleEndian(b[8..]))
            : null;

    private static (int, int)? Bmp(ReadOnlySpan<byte> b)
    {
        if (b.Length < 26 || b[0] != 'B' || b[1] != 'M')
        {
            return null;
        }

        // BITMAPCOREHEADER has 16-bit sides; every later header 32-bit ones, a negative height for rows from the top
        return BinaryPrimitives.ReadInt32LittleEndian(b[14..]) == 12
            ? (BinaryPrimitives.ReadUInt16LittleEndian(b[18..]), BinaryPrimitives.ReadUInt16LittleEndian(b[20..]))
            : (BinaryPrimitives.ReadInt32LittleEndian(b[18..]), Height(BinaryPrimitives.ReadInt32LittleEndian(b[22..])));
    }

    // int.MinValue has no positive value: a header that says it is no size
    private static int Height(int rows) => rows == int.MinValue ? 0 : Math.Abs(rows);

    private static (int, int)? WebP(ReadOnlySpan<byte> b)
    {
        if (b.Length < 30 || !b[..4].SequenceEqual("RIFF"u8) || !b.Slice(8, 4).SequenceEqual("WEBP"u8))
        {
            return null;
        }

        var chunk = b.Slice(12, 4);
        if (chunk.SequenceEqual("VP8 "u8))
        {
            // A key frame's start code, then 14 bits of each side and 2 of scaling
            return b[23] == 0x9d && b[24] == 0x01 && b[25] == 0x2a
                ? (BinaryPrimitives.ReadUInt16LittleEndian(b[26..]) & 0x3fff, BinaryPrimitives.ReadUInt16LittleEndian(b[28..]) & 0x3fff)
                : null;
        }

        if (chunk.SequenceEqual("VP8L"u8))
        {
            // The signature 0x2f, then 14 bits of each side less one
            if (b[20] != 0x2f)
            {
                return null;
            }

            var bits = BinaryPrimitives.ReadUInt32LittleEndian(b[21..]);
            return ((int)(bits & 0x3fff) + 1, (int)((bits >> 14) & 0x3fff) + 1);
        }

        // VP8X: 24 bits of each side less one, after the flags
        return chunk.SequenceEqual("VP8X"u8)
            ? (UInt24(b[24..]) + 1, UInt24(b[27..]) + 1)
            : null;

        static int UInt24(ReadOnlySpan<byte> s) => s[0] | s[1] << 8 | s[2] << 16;
    }

    private static (int, int)? Jpeg(ReadOnlySpan<byte> b)
    {
        if (b.Length < 4 || b[0] != 0xff || b[1] != 0xd8)
        {
            return null;
        }

        var i = 2;
        while (i + 3 < b.Length)
        {
            if (b[i] != 0xff)
            {
                return null;
            }

            var marker = b[i + 1];
            if (marker == 0xff)
            {
                // Fill bytes before a marker
                i++;
                continue;
            }

            i += 2;
            if (marker is 0x01 or (>= 0xd0 and <= 0xd8))
            {
                // A marker with no length: TEM, RSTn, SOI
                continue;
            }

            if (marker is 0xd9 or 0xda)
            {
                // The end, or the scan, before a frame header
                return null;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(b[i..]);
            if (length < 2)
            {
                return null;
            }

            // SOF0 to SOF15, but DHT (C4), JPG (C8) and DAC (CC): precision, then the height and the width
            if (marker is >= 0xc0 and <= 0xcf and not 0xc4 and not 0xc8 and not 0xcc)
            {
                return i + 7 <= b.Length
                    ? (BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 3)..]))
                    : null;
            }

            i += length;
        }

        return null;
    }
}
