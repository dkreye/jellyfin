using System;
using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using Xunit;

namespace Jellyfin.Drawing.Skia.Tests;

public sealed class SkiaHelperTests : IDisposable
{
    // The smallest GIF: one frame of one pixel
    private static readonly byte[] _gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7");

    private readonly string _root = Directory.CreateTempSubdirectory("skiahelper").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void GetNextValidImage_SkipsUnreadableImages()
    {
        var gif = Path.Combine(_root, "a.gif");
        File.WriteAllBytes(gif, _gif);
        var broken = Path.Combine(_root, "b.jpg");
        File.WriteAllText(broken, "no image");
        var valid = Path.Combine(_root, "c.png");
        using (var bitmap = new SKBitmap(7, 5))
        using (var stream = new SKFileWStream(valid))
        {
            Assert.True(bitmap.Encode(stream, SKEncodedImageFormat.Png, 90));
        }

        var encoder = new SkiaEncoder(NullLogger<SkiaEncoder>.Instance, null!);
        using var image = SkiaHelper.GetNextValidImage(encoder, [broken, gif, valid], 0, out _);

        Assert.NotNull(image);
    }
}
