using System.Linq;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Audio;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Providers.Manager;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.Manager;

public class ImageSaverTests
{
    [Theory]
    [InlineData(ImageType.Primary, "image/jpeg", "/media/Film/poster.jpg")]
    [InlineData(ImageType.Backdrop, "image/jpeg", "/media/Film/fanart.jpg")]
    [InlineData(ImageType.Logo, "image/png", "/media/Film/clearlogo.png")]
    [InlineData(ImageType.Thumb, "image/jpeg", "/media/Film/landscape.jpg")]
    [InlineData(ImageType.Art, "image/png", "/media/Film/clearart.png")]
    public void GetSavePaths_OwnFolder(ImageType type, string mimeType, string expected)
        => Assert.Equal(expected, GetSavePath(new Movie { Path = "/media/Film/Film (2001).mkv" }, type, 0, mimeType));

    [Theory]
    [InlineData(ImageType.Primary, "image/jpeg", "/media/Film (2001)-poster.jpg")]
    [InlineData(ImageType.Backdrop, "image/jpeg", "/media/Film (2001)-fanart.jpg")]
    [InlineData(ImageType.Logo, "image/png", "/media/Film (2001)-clearlogo.png")]
    public void GetSavePaths_MixedFolder(ImageType type, string mimeType, string expected)
        => Assert.Equal(expected, GetSavePath(new Movie { Path = "/media/Film (2001).mkv", IsInMixedFolder = true }, type, 0, mimeType));

    [Fact]
    public void GetSavePaths_Series()
    {
        var series = new Series { Path = "/media/Serie" };

        Assert.Equal("/media/Serie/poster.jpg", GetSavePath(series, ImageType.Primary, 0));
        Assert.Equal("/media/Serie/fanart.jpg", GetSavePath(series, ImageType.Backdrop, 0));
        Assert.Equal("/media/Serie/clearlogo.png", GetSavePath(series, ImageType.Logo, 0, "image/png"));
    }

    [Fact]
    public void GetSavePaths_Music_StaysFolder()
        => Assert.Equal("/media/Album/folder.jpg", GetSavePath(new MusicAlbum { Path = "/media/Album" }, ImageType.Primary, 0));

    [Theory]
    // Images of the former names, or in another folder, leave the name to the new one
    [InlineData(1, "/media/Film/fanart.jpg", "/config/metadata/backdrop.jpg")]
    [InlineData(1, "/media/Film/fanart.jpg", "/media/Film/backdrop1.jpg")]
    // Further images
    [InlineData(1, "/media/Film/extrafanart/fanart1.jpg", "/media/Film/fanart.jpg")]
    [InlineData(1, "/media/Film/extrafanart/fanart1.jpg", "/media/Film/fanart.png")]
    [InlineData(2, "/media/Film/extrafanart/fanart2.jpg", "/media/Film/fanart.jpg", "/media/Film/extrafanart/fanart1.jpg")]
    // Replacing an image
    [InlineData(0, "/media/Film/fanart.jpg", "/media/Film/fanart.jpg", "/media/Film/extrafanart/fanart1.jpg")]
    // Replacing an image must not overwrite another one
    [InlineData(0, "/media/Film/extrafanart/fanart1.jpg", "/media/Film/backdrop.jpg", "/media/Film/fanart.jpg")]
    public void GetSavePaths_FurtherBackdrops(int index, string expected, params string[] existing)
    {
        var movie = new Movie { Path = "/media/Film/Film (2001).mkv", ImageInfos = GetBackdrops(existing) };

        Assert.Equal(expected, GetSavePath(movie, ImageType.Backdrop, index));
    }

    [Fact]
    public void GetSavePaths_FurtherBackdrops_MixedFolder_NameIsRead()
    {
        var movie = new Movie
        {
            Path = "/media/Film.mkv",
            IsInMixedFolder = true,
            ImageInfos = GetBackdrops("/media/Film-fanart.jpg")
        };

        Assert.Equal("/media/Film-fanart-1.jpg", GetSavePath(movie, ImageType.Backdrop, 1));
    }

    private static ItemImageInfo[] GetBackdrops(params string[] paths)
        => paths.Select(i => new ItemImageInfo { Path = i, Type = ImageType.Backdrop }).ToArray();

    private static string GetSavePath(BaseItem item, ImageType type, int index, string mimeType = "image/jpeg")
    {
        var config = new Mock<IServerConfigurationManager>();
        config.Setup(i => i.GetConfiguration("xbmcmetadata")).Returns(new XbmcMetadataOptions());
        var saver = new ImageSaver(config.Object, Mock.Of<ILibraryMonitor>(), Mock.Of<IFileSystem>(), NullLogger.Instance);

        return Assert.Single(saver.GetSavePaths(item, type, index, mimeType, true)).Replace('\\', '/');
    }
}
