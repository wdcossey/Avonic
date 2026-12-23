using System.Buffers.Binary;
using System.Text;
using Avalonia.Media;
using Avalonia.Media.Fonts;

namespace Avonic.Components.Tests;

/// <summary>
/// Roboto with taller lines, as many fonts' are: the files in <c>tools/fonts/roboto/</c>, with an ascent of 2700 and a descent of
/// 1000 of 2048 written into them in memory, in place of Roboto's 1900 and 500. The glyphs are Roboto's own, so text drawn whole
/// has exactly Roboto's ink, on every machine, with no other font installed. Its <c>line-height: normal</c> in Chromium, given
/// the same bytes: 25 at 14 px, 29 at 16, 36 at 20 (Roboto: 16, 19, 24).
/// </summary>
internal sealed class TallRoboto : FontCollectionBase
{
    private const short Ascent = 2700;
    private const short Descent = 1000;

    /// <summary>
    /// As long as <c>Roboto</c>, which it replaces in the files' name tables: Avalonia applies <c>WithRoboto()</c>'s mapping of the
    /// name <c>Roboto</c> to a family of any collection.
    /// </summary>
    private const string Name = "Taller";

    public TallRoboto()
    {
        foreach (var file in new[] { "Roboto-Regular.ttf", "Roboto-Medium.ttf", "Roboto-Bold.ttf" })
        {
            var font = File.ReadAllBytes(RepoRoot.File("tools", "fonts", "roboto", file));
            Assert.True(TryAddGlyphTypeface(new MemoryStream(Taller(font)), out _), file);
        }
    }

    public static FontFamily Family { get; } = new("fonts:Avonic.Tests.Tall#" + Name);

    public override Uri Key { get; } = new("fonts:Avonic.Tests.Tall", UriKind.Absolute);

    private static byte[] Taller(byte[] font)
    {
        void Write(int at, short value) => BinaryPrimitives.WriteInt16BigEndian(font.AsSpan(at), value);

        var hhea = Table(font, "hhea");
        Write(hhea + 4, Ascent);
        Write(hhea + 6, -Descent);
        Write(hhea + 8, 0);

        // sTypoAscender, sTypoDescender, sTypoLineGap, usWinAscent and usWinDescent, whichever of them a platform reads.
        var os2 = Table(font, "OS/2");
        Write(os2 + 68, Ascent);
        Write(os2 + 70, -Descent);
        Write(os2 + 72, 0);
        Write(os2 + 74, Ascent);
        Write(os2 + 76, Descent);

        var names = font.AsSpan(Table(font, "name"));
        foreach (var encoding in new[] { Encoding.BigEndianUnicode, Encoding.ASCII })
        {
            var (from, to) = (encoding.GetBytes("Roboto"), encoding.GetBytes(Name));
            for (int at; (at = names.IndexOf(from)) >= 0;)
            {
                to.CopyTo(names[at..]);
            }
        }

        return font;
    }

    private static int Table(byte[] font, string tag)
    {
        var count = BinaryPrimitives.ReadUInt16BigEndian(font.AsSpan(4));
        for (var i = 0; i < count; i++)
        {
            var record = font.AsSpan(12 + 16 * i, 16);
            if (Encoding.ASCII.GetString(record[..4]) == tag)
            {
                return (int)BinaryPrimitives.ReadUInt32BigEndian(record[8..]);
            }
        }

        throw new InvalidDataException($"The font has no {tag} table.");
    }
}
