using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avonic.Components.Controls;
using SkiaSharp;

namespace Avonic.Components.Tests.Controls;

/// <summary>
/// Behaviour 16 from docs/components/ion-img/PLAN.md: the default loader, <see cref="ImgLoader"/>, with no network. A file, a
/// <c>data:</c> URI, an app's asset and a server on the loopback. And behaviour 19's loader (#346): the picture's size from its
/// header, and its decoding at the size shown.
/// </summary>
public class AvonicImgLoaderTests
{
    private static Bitmap Load(string src) => ImgLoader.LoadAsync(src, ImgDecodeSize.Whole, CancellationToken.None).GetAwaiter().GetResult().Bitmap;

    private static Exception Fails(string src) =>
        Assert.ThrowsAny<Exception>(() => ImgLoader.LoadAsync(src, ImgDecodeSize.Whole, CancellationToken.None).GetAwaiter().GetResult());

    private static string TempPicture(int width, int height)
    {
        var path = Path.Combine(Path.GetTempPath(), $"avonic-img-{Guid.NewGuid():N}.png");
        File.WriteAllBytes(path, TestPicture.Png(width, height));
        return path;
    }

    [AvaloniaFact]
    public void B16_A_File_Path_And_A_File_Uri_Load()
    {
        var path = TempPicture(30, 20);
        try
        {
            Assert.Equal(new PixelSize(30, 20), Load(path).PixelSize);
            Assert.Equal(new PixelSize(30, 20), Load(new Uri(path).AbsoluteUri).PixelSize);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void B16_A_Path_Is_Read_As_It_Is_Written_And_A_File_Uri_Is_Unescaped()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"avonic-img-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);
        try
        {
            // A file whose name has %41 in it, which a URI would read as A
            var path = Path.Combine(dir, "a%41b.png");
            File.WriteAllBytes(path, TestPicture.Png(14, 10));
            Assert.Equal(new PixelSize(14, 10), Load(path).PixelSize);
            var uri = "file://" + (path.StartsWith('/') ? "" : "/") + path.Replace(Path.DirectorySeparatorChar, '/').Replace("%", "%25");
            Assert.Equal(new PixelSize(14, 10), Load(uri).PixelSize);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [AvaloniaFact]
    public void B16_A_Relative_Path_Is_Relative_To_The_Working_Directory()
    {
        var path = TempPicture(12, 10);
        var previous = Environment.CurrentDirectory;
        try
        {
            Environment.CurrentDirectory = Path.GetDirectoryName(path)!;
            Assert.Equal(new PixelSize(12, 10), Load(Path.GetFileName(path)).PixelSize);
        }
        finally
        {
            Environment.CurrentDirectory = previous;
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void B16_A_Data_Uri_In_Base64_Loads_And_Any_Other_Does_Not()
    {
        var base64 = Convert.ToBase64String(TestPicture.Png(8, 6));
        Assert.Equal(new PixelSize(8, 6), Load("data:image/png;base64," + base64).PixelSize);
        Assert.Equal(new PixelSize(8, 6), Load("DATA:image/png;BASE64," + base64).PixelSize);
        Fails("data:image/svg+xml,<svg xmlns='http://www.w3.org/2000/svg'/>");

        // Without ;base64 the text is the bytes, as a browser reads it, so base64 text there isn't a picture
        Fails("data:image/png," + base64);
        Fails("data:image/png;base64");
    }

    [AvaloniaFact]
    public void B16_An_Asset_Is_Read_And_A_Missing_One_Is_Not_Found()
    {
        // The test project's one asset is an SVG, which Bitmap doesn't decode: it's read, and then it fails to decode
        var svg = Fails("avares://Avonic.Components.Tests/Controls/TestIcon.svg");
        Assert.IsNotType<FileNotFoundException>(svg);
        Assert.IsType<FileNotFoundException>(Fails("avares://Avonic.Components.Tests/Controls/Missing.png"), exactMatch: false);
    }

    [AvaloniaFact]
    public void B16_An_Empty_Src_Another_Scheme_And_Bytes_That_Are_Not_A_Picture_Fail()
    {
        Fails("");
        Fails("ftp://127.0.0.1/a.png");
        var path = Path.Combine(Path.GetTempPath(), $"avonic-img-{Guid.NewGuid():N}.png");
        File.WriteAllText(path, "not a png");
        try
        {
            Fails(path);
            Fails(path + ".missing");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void B16_Http_Loads_From_A_Server_And_A_404_Fails()
    {
        using var server = new LoopbackServer(TestPicture.Png(20, 10));
        Assert.Equal(new PixelSize(20, 10), Load(server.Url("/picture.png")).PixelSize);
        Fails(server.Url("/missing.png"));
    }

    [AvaloniaFact]
    public void B16_The_Control_Loads_Through_It_And_Raises_DidLoad_Or_IonError()
    {
        var path = TempPicture(300, 200);
        try
        {
            var ok = new AvonicImg { Src = path };
            var bad = new AvonicImg { Src = path + ".missing" };
            var events = new List<string>();
            ok.IonImgDidLoad += (_, _) => events.Add("ok didLoad");
            bad.IonError += (_, _) => events.Add("bad error");
            using var scene = new Scene(new StackPanel { Children = { ok, bad } });

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (events.Count < 2 && DateTime.UtcNow < deadline)
            {
                Dispatcher.UIThread.RunJobs();
                scene.Window.UpdateLayout();
                Thread.Sleep(5);
            }

            Assert.Equal(["bad error", "ok didLoad"], events.Order());
            Assert.Equal(new PixelSize(300, 200), ok.Picture!.Bitmap.PixelSize);
        }
        finally
        {
            File.Delete(path);
        }
    }

    // ── 19. Decoded at the size shown (#346) ─────────────────────────────────────────────────

    /// <summary>Encoded by Skia, as a phone's camera or a server would give it.</summary>
    internal static byte[] Encoded(SKEncodedImageFormat format, int width, int height, int quality = 85, bool alpha = false)
    {
        using var bitmap = new SKBitmap(width, height, SKColorType.Rgba8888, alpha ? SKAlphaType.Unpremul : SKAlphaType.Opaque);
        using (var canvas = new SKCanvas(bitmap))
        using (var paint = new SKPaint())
        {
            paint.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(width, height),
                [new SKColor(40, 120, 200, (byte)(alpha ? 128 : 255)), new SKColor(250, 60, 80)], SKShaderTileMode.Clamp);
            canvas.DrawRect(0, 0, width, height, paint);
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, quality);
        return data.ToArray();
    }

    private static PixelSize Decoded(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        using var bitmap = new Bitmap(stream);
        return bitmap.PixelSize;
    }

    private static PixelSize? Header(byte[] bytes) => ImgHeader.TryReadSize(bytes, out var size) ? size : null;

    /// <summary>A 24-bit BMP of 3 × 2, rows from the bottom, or from the top with a negative height.</summary>
    private static byte[] Bmp(bool topDown)
    {
        var bytes = new byte[14 + 40 + 12 * 2];
        "BM"u8.CopyTo(bytes);
        BitConverter.GetBytes(bytes.Length).CopyTo(bytes, 2);
        BitConverter.GetBytes(54).CopyTo(bytes, 10);
        BitConverter.GetBytes(40).CopyTo(bytes, 14);
        BitConverter.GetBytes(3).CopyTo(bytes, 18);
        BitConverter.GetBytes(topDown ? -2 : 2).CopyTo(bytes, 22);
        BitConverter.GetBytes((short)1).CopyTo(bytes, 26);
        BitConverter.GetBytes((short)24).CopyTo(bytes, 28);
        return bytes;
    }

    /// <summary>The usual 1 × 1 GIF, with its screen made <paramref name="width"/> × <paramref name="height"/>.</summary>
    private static byte[] Gif(int width, int height)
    {
        byte[] bytes = [0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00, 0xff, 0xff, 0xff, 0x00, 0x00, 0x00,
            0x21, 0xf9, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, 0x2c, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02,
            0x44, 0x01, 0x00, 0x3b];
        BitConverter.GetBytes((ushort)width).CopyTo(bytes, 6);
        BitConverter.GetBytes((ushort)height).CopyTo(bytes, 8);
        return bytes;
    }

    [AvaloniaFact]
    public void B19_The_Header_Gives_The_Size_Avalonia_Decodes_For_Every_Format_It_Reads()
    {
        var webpLossy = Encoded(SKEncodedImageFormat.Webp, 301, 203, 80);
        var webpLossless = Encoded(SKEncodedImageFormat.Webp, 301, 203, 100);
        var webpExtended = Encoded(SKEncodedImageFormat.Webp, 301, 203, 80, alpha: true);
        Assert.Equal("VP8 ", Encoding.ASCII.GetString(webpLossy, 12, 4));
        Assert.Equal("VP8L", Encoding.ASCII.GetString(webpLossless, 12, 4));
        Assert.Equal("VP8X", Encoding.ASCII.GetString(webpExtended, 12, 4));

        byte[][] pictures =
        [
            Encoded(SKEncodedImageFormat.Png, 301, 203),
            Encoded(SKEncodedImageFormat.Jpeg, 301, 203),
            Encoded(SKEncodedImageFormat.Jpeg, 4000, 3000),
            webpLossy, webpLossless, webpExtended,
            Gif(1, 1), Gif(5, 3),
            Bmp(topDown: false), Bmp(topDown: true),
        ];
        foreach (var picture in pictures)
        {
            Assert.Equal(Decoded(picture), Header(picture));
        }
    }

    [AvaloniaFact]
    public void B19_The_Header_Of_A_Jpeg_Is_Found_Past_Other_Segments_And_In_Any_Frame_Type()
    {
        var jpeg = Encoded(SKEncodedImageFormat.Jpeg, 640, 480);

        // An APP1 segment, as EXIF is, holding bytes that look like a frame header: it's skipped by its length
        byte[] app1 = [0xff, 0xe1, 0x00, 0x0c, 0xff, 0xc0, 0x00, 0x11, 0x08, 0x00, 0x01, 0x00, 0x01, 0x03];
        var withExif = jpeg[..2].Concat(app1).Concat(jpeg[2..]).ToArray();
        Assert.Equal(new PixelSize(640, 480), Header(withExif));
        Assert.Equal(new PixelSize(640, 480), Decoded(withExif));

        // A progressive frame (SOF2) has the same header as a baseline one
        var sof = jpeg.AsSpan().IndexOf([(byte)0xff, (byte)0xc0]);
        var progressive = jpeg.ToArray();
        progressive[sof + 1] = 0xc2;
        Assert.Equal(new PixelSize(640, 480), Header(progressive));
    }

    [AvaloniaFact]
    public void B19_A_Header_It_Cannot_Read_Gives_No_Size()
    {
        Assert.Null(Header([]));
        Assert.Null(Header("not a picture"u8.ToArray()));
        Assert.Null(Header(Encoded(SKEncodedImageFormat.Png, 30, 20)[..20]));
        Assert.Null(Header(Encoded(SKEncodedImageFormat.Jpeg, 30, 20)[..100]));
        Assert.Null(Header(Encoded(SKEncodedImageFormat.Webp, 30, 20)[..20]));

        // A height with no positive value, which has no size rather than failing the load
        var bmp = Bmp(topDown: false);
        BinaryPrimitives.WriteInt32LittleEndian(bmp.AsSpan(22), int.MinValue);
        Assert.Null(Header(bmp));
    }

    [AvaloniaTheory]
    // One side known: that side's scale, whatever the fit
    [InlineData(400, 0, Stretch.Uniform, 0.1, true)]
    [InlineData(400, 0, Stretch.UniformToFill, 0.1, true)]
    [InlineData(0, 300, Stretch.Uniform, 0.1, false)]
    // Both: contain the smaller, cover and fill the larger
    [InlineData(400, 600, Stretch.Uniform, 0.1, true)]
    [InlineData(400, 600, Stretch.UniformToFill, 0.2, false)]
    [InlineData(400, 600, Stretch.Fill, 0.2, false)]
    // Never more than the picture's own; none at its own size; no box, whole
    [InlineData(8000, 0, Stretch.Uniform, 1, true)]
    [InlineData(400, 300, Stretch.None, 1, true)]
    [InlineData(0, 0, Stretch.UniformToFill, 1, true)]
    public void B19_The_Scale_Is_The_One_The_Picture_Is_Shown_At(int width, int height, Stretch fit, double scale, bool byWidth)
    {
        Assert.Equal(scale, new ImgDecodeSize(width, height, fit).ScaleFor(new PixelSize(4000, 3000), out var side), 6);
        Assert.Equal(byWidth, side);
    }

    [AvaloniaTheory]
    // An avatar of 64 at 2.625, cover: by its height, the width as Avalonia works it out
    [InlineData(168, 168, Stretch.UniformToFill, 224, 168)]
    // Contain in the same box: by its width
    [InlineData(168, 168, Stretch.Uniform, 168, 126)]
    // As wide as its parent, sized by the picture below
    [InlineData(940, 0, Stretch.Uniform, 940, 705)]
    // A box larger than the picture, or none: whole
    [InlineData(5000, 0, Stretch.Uniform, 4000, 3000)]
    [InlineData(0, 0, Stretch.Uniform, 4000, 3000)]
    public void B19_The_Loader_Decodes_At_The_Size_Shown_And_Keeps_The_Pictures_Own(int width, int height, Stretch fit, int w, int h)
    {
        var path = Path.Combine(Path.GetTempPath(), $"avonic-img-{Guid.NewGuid():N}.jpg");
        File.WriteAllBytes(path, Encoded(SKEncodedImageFormat.Jpeg, 4000, 3000));
        try
        {
            using var picture = ImgLoader.LoadAsync(path, new ImgDecodeSize(width, height, fit), CancellationToken.None).GetAwaiter().GetResult();
            Assert.Equal(new PixelSize(w, h), picture.Bitmap.PixelSize);
            Assert.Equal(new PixelSize(4000, 3000), picture.Intrinsic);
            Assert.Equal(new Size(4000, 3000), picture.Size);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [AvaloniaFact]
    public void B19_A_Picture_Whose_Size_Is_Not_Known_Decodes_Whole()
    {
        // A format the header doesn't read, ICO, which Avalonia decodes: whole, however small the box
        var ico = Ico(Encoded(SKEncodedImageFormat.Png, 64, 48));
        var src = "data:image/x-icon;base64," + Convert.ToBase64String(ico);
        using var picture = ImgLoader.LoadAsync(src, new ImgDecodeSize(16, 16, Stretch.Uniform), CancellationToken.None).GetAwaiter().GetResult();
        Assert.Equal(new PixelSize(64, 48), picture.Bitmap.PixelSize);
        Assert.False(picture.IsReduced);
    }

    /// <summary>An ICO holding one PNG.</summary>
    private static byte[] Ico(byte[] png)
    {
        var header = new byte[6 + 16];
        header[2] = 1;
        header[4] = 1;
        header[6] = (byte)Decoded(png).Width;
        header[7] = (byte)Decoded(png).Height;
        header[10] = 1;
        header[12] = 32;
        BitConverter.GetBytes(png.Length).CopyTo(header, 14);
        BitConverter.GetBytes(header.Length).CopyTo(header, 18);
        return header.Concat(png).ToArray();
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void B19_A_Response_Over_The_Limit_Fails_By_Its_Length_Or_As_It_Is_Read(bool contentLength)
    {
        var png = TestPicture.Png(20, 10);
        var previous = ImgLoader.MaxResponseBytes;
        using var server = new LoopbackServer(png, contentLength);
        try
        {
            ImgLoader.MaxResponseBytes = png.Length;
            Assert.Equal(new PixelSize(20, 10), Load(server.Url("/picture.png")).PixelSize);
            ImgLoader.MaxResponseBytes = png.Length - 1;
            Assert.IsType<InvalidDataException>(Fails(server.Url("/picture.png")), exactMatch: false);
        }
        finally
        {
            ImgLoader.MaxResponseBytes = previous;
        }
    }

    [AvaloniaFact]
    public void B19_A_Response_Whose_Length_Is_Over_The_Limit_Fails_Before_It_Is_Read()
    {
        var png = TestPicture.Png(20, 10);
        var previous = ImgLoader.MaxResponseBytes;

        // It says it's larger than it is: read, it would end early, an HttpIOException, not the limit's
        using var server = new LoopbackServer(png, declaredLength: png.Length + 1000);
        try
        {
            ImgLoader.MaxResponseBytes = png.Length + 500;
            Assert.IsType<InvalidDataException>(Fails(server.Url("/picture.png")), exactMatch: false);
        }
        finally
        {
            ImgLoader.MaxResponseBytes = previous;
        }
    }

    /// <summary>A server on the loopback that answers <c>/picture.png</c> with a PNG, anything else with a 404, and a request with no
    /// <c>User-Agent</c> with a 403. Without a <c>Content-Length</c>, the body ends when the connection closes; with
    /// <c>declaredLength</c>, it says that length, whatever it sends.</summary>
    private sealed class LoopbackServer : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _stop = new();

        public LoopbackServer(byte[] png, bool contentLength = true, int? declaredLength = null)
        {
            _listener.Start();
            _ = Task.Run(async () =>
            {
                while (!_stop.IsCancellationRequested)
                {
                    using var client = await _listener.AcceptTcpClientAsync(_stop.Token);
                    await using var stream = client.GetStream();
                    using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                    var requestLine = await reader.ReadLineAsync() ?? "";
                    var named = false;
                    while (await reader.ReadLineAsync() is { Length: > 0 } header)
                    {
                        named |= header.StartsWith("User-Agent:", StringComparison.OrdinalIgnoreCase);
                    }

                    // As some servers do, a request that doesn't say what it is gets a 403
                    var found = named && requestLine.Split(' ') is [_, "/picture.png", ..];
                    // A 404 with a picture in it, so that only its status can fail it
                    var body = png;
                    var head = $"HTTP/1.1 {(found ? "200 OK" : named ? "404 Not Found" : "403 Forbidden")}\r\nContent-Type: image/png\r\n" +
                               (contentLength ? $"Content-Length: {declaredLength ?? body.Length}\r\n" : "") + "Connection: close\r\n\r\n";
                    await stream.WriteAsync(Encoding.ASCII.GetBytes(head));
                    await stream.WriteAsync(body);
                }
            });
        }

        public string Url(string path) => $"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}{path}";

        public void Dispose()
        {
            _stop.Cancel();
            _listener.Stop();
        }
    }
}
