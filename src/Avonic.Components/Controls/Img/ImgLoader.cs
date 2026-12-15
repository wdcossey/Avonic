using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Avonic.Components.Controls;

/// <summary>
/// What a browser does for an <c>&lt;img src&gt;</c>, for <see cref="AvonicImg"/>: reads the bytes and decodes them, off the UI
/// thread, as <c>decoding="async"</c> does. Anything that fails throws, which is <c>ionError</c>.
/// </summary>
/// <remarks>
/// <list type="table">
/// <item><term><c>http:</c>, <c>https:</c></term><description>One shared <see cref="HttpClient"/>; a status that isn't success fails, and so does a body over <see cref="MaxResponseBytes"/>.</description></item>
/// <item><term><c>data:…;base64,…</c></term><description>Decoded from the URI. Not base64 fails.</description></item>
/// <item><term><c>avares:</c></term><description>An app's own asset, through <see cref="AssetLoader"/>.</description></item>
/// <item><term><c>file:</c>, or a path</term><description>A file. A relative path is relative to the working directory.</description></item>
/// <item><term><c>""</c>, or another scheme</term><description>Fails, as Chromium fails <c>src=""</c>.</description></item>
/// </list>
/// Whatever Avalonia's <see cref="Bitmap"/> decodes loads: PNG, JPEG, WebP, BMP, a GIF's first frame. SVG doesn't. A picture
/// shown smaller than its own size is decoded at the size shown, where its header says its size (<see cref="ImgHeader"/>).
/// </remarks>
internal static class ImgLoader
{
    /// <summary>
    /// One client for every image, which says what it is and what it takes, as a browser does: some servers turn away a request
    /// with no <c>User-Agent</c>.
    /// </summary>
    private static readonly Lazy<HttpClient> s_http = new(() =>
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Avonic (+https://github.com/wdcossey/Avonic)");
        client.DefaultRequestHeaders.Accept.ParseAdd("image/webp,image/png,image/jpeg,image/*;q=0.8,*/*;q=0.5");
        return client;
    });

    /// <summary>
    /// The most an <c>http:</c> or <c>https:</c> response may hold, 64 MiB, more than any photo a phone takes: a larger one, by
    /// its <c>Content-Length</c> or as it's read, fails, as <c>ionError</c>, rather than taking the app's memory (#346). A browser
    /// has no such limit. Tests lower it.
    /// </summary>
    internal static long MaxResponseBytes { get; set; } = 64L * 1024 * 1024;

    /// <summary>
    /// Reads and decodes <paramref name="src"/> on the thread pool, so that nothing of it runs on the caller's thread, at the size
    /// <paramref name="size"/> shows it (#346).
    /// </summary>
    public static Task<ImgPicture> LoadAsync(string src, ImgDecodeSize size, CancellationToken cancellationToken) =>
        Task.Run(async () => Decode(await ReadAsync(src, cancellationToken).ConfigureAwait(false), size), cancellationToken);

    /// <summary>
    /// Decodes the bytes at the size shown: where the box shows the picture smaller than its own size, read from its header, to
    /// the box's side that gives the scale (<see cref="Bitmap.DecodeToWidth"/>, <see cref="Bitmap.DecodeToHeight"/>), and
    /// otherwise whole. Tests wrap it to see which thread it runs on.
    /// </summary>
    internal static Func<byte[], ImgDecodeSize, ImgPicture> Decode { get; set; } = static (bytes, size) =>
    {
        using var stream = new MemoryStream(bytes, writable: false);
        if (size != ImgDecodeSize.Whole && ImgHeader.TryReadSize(bytes, out var picture)
            && size.ScaleFor(picture, out var byWidth) is var scale and < 1)
        {
            // The other side as Avalonia works it out, truncated: a side it would make 0 can't be decoded, so it decodes whole
            var side = (int)Math.Ceiling((byWidth ? picture.Width : picture.Height) * scale);
            var other = (int)((double)(byWidth ? picture.Height : picture.Width) / (byWidth ? picture.Width : picture.Height) * side);
            if (side >= 1 && other >= 1)
            {
                var decoded = byWidth
                    ? Bitmap.DecodeToWidth(stream, side, BitmapInterpolationMode.HighQuality)
                    : Bitmap.DecodeToHeight(stream, side, BitmapInterpolationMode.HighQuality);
                return new ImgPicture(decoded, picture);
            }
        }

        return new ImgPicture(new Bitmap(stream));
    };

    private static async Task<byte[]> ReadAsync(string src, CancellationToken cancellationToken)
    {
        if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            var comma = src.IndexOf(',');
            if (comma < 0 || !src.AsSpan(0, comma).EndsWith(";base64", StringComparison.OrdinalIgnoreCase))
            {
                throw new NotSupportedException("Only a data: URI in base64 is read.");
            }

            return Convert.FromBase64String(Uri.UnescapeDataString(src[(comma + 1)..]));
        }

        // A path is read as it's written: a URI would read %41 in a file's name as A. Only a file: URI is unescaped.
        if (Uri.TryCreate(src, UriKind.Absolute, out var uri)
            && (!uri.IsFile || src.StartsWith("file:", StringComparison.OrdinalIgnoreCase)))
        {
            switch (uri.Scheme)
            {
                case "http":
                case "https":
                {
                    using var response = await s_http.Value
                        .GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                        .ConfigureAwait(false);
                    response.EnsureSuccessStatusCode();
                    return await ReadAtMostAsync(response.Content, cancellationToken).ConfigureAwait(false);
                }
                case "avares":
                {
                    await using var asset = AssetLoader.Open(uri);
                    using var copy = new MemoryStream();
                    await asset.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
                    return copy.ToArray();
                }
                case "file":
                    return await File.ReadAllBytesAsync(uri.LocalPath, cancellationToken).ConfigureAwait(false);
                default:
                    throw new NotSupportedException($"An image can't be loaded from a {uri.Scheme}: URI.");
            }
        }

        // A path, relative to the working directory. An empty one throws, as Chromium fails src=""
        return await File.ReadAllBytesAsync(src, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>A response's body, failing as soon as it's known to be over <see cref="MaxResponseBytes"/>.</summary>
    private static async Task<byte[]> ReadAtMostAsync(HttpContent content, CancellationToken cancellationToken)
    {
        var limit = MaxResponseBytes;
        var length = content.Headers.ContentLength;
        if (length > limit)
        {
            throw new InvalidDataException($"The picture's response is {length} bytes, over the limit of {limit}.");
        }

        await using var body = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        // Room for what it says it holds, up to a megabyte: a length that says more than it sends takes no more
        using var copy = new MemoryStream(length is { } known ? (int)Math.Min(known, 1 << 20) : 0);
        var buffer = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
        {
            if (copy.Length + read > limit)
            {
                throw new InvalidDataException($"The picture's response is over the limit of {limit} bytes.");
            }

            copy.Write(buffer, 0, read);
        }

        return copy.Length == copy.Capacity ? copy.GetBuffer() : copy.ToArray();
    }
}
