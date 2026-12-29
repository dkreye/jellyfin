using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.IO;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.LocalMetadata.Images;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Providers.Manager;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.Manager;

public sealed class OutputFolderImageTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("outputimages").FullName;
    private readonly string _media;
    private readonly string _output;
    private readonly Mock<IFileSystem> _fileSystem = new();
    private readonly Mock<Video> _item = new() { CallBase = true };

    public OutputFolderImageTests()
    {
        BaseItem.FileSystem ??= Mock.Of<IFileSystem>();
        BaseItem.MediaSourceManager ??= Mock.Of<IMediaSourceManager>();
        _media = Path.Combine(_root, "media", "Film");
        var folder = Directory.CreateDirectory(Path.Combine(_root, "output")).FullName;
        Environment.SetEnvironmentVariable(OutputFolder.FolderVariable, folder);
        _output = OutputFolder.GetFolder(_media)!;

        _fileSystem.Setup(i => i.GetFileInfo(It.IsAny<string>())).Returns((string path) => GetFile(path));
        _fileSystem.Setup(i => i.GetFiles(It.IsAny<string>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .Returns((string path, IReadOnlyList<string> _, bool _, bool _) => Directory.GetFiles(path).Select(GetFile).ToArray());

        _item.Setup(i => i.IsSaveLocalMetadataEnabled()).Returns(true);
        _item.Setup(i => i.GetInternalMetadataPath()).Returns(Path.Combine(_root, "metadata"));
        _item.SetupGet(i => i.ContainingFolderPath).Returns(_media);
        _item.SetupGet(i => i.SupportsLocalMetadata).Returns(true);
        _item.Object.Path = Path.Combine(_media, "Film.mkv");
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(OutputFolder.FolderVariable, null);
        Directory.Delete(_root, true);
    }

    [Fact]
    public async Task SaveImage_MediaCannotBeWritten_UsesTheOutput()
    {
        // A file in place of the folder, so nothing can be created below
        await File.WriteAllTextAsync(Path.Combine(_root, "media"), string.Empty, TestContext.Current.CancellationToken);

        await SaveAsync(ImageType.Primary);
        await SaveAsync(ImageType.Backdrop);
        await SaveAsync(ImageType.Backdrop);

        Assert.Equal(
            [Path.Combine(_output, "poster.jpg"), Path.Combine(_output, "fanart.jpg"), Path.Combine(_output, "extrafanart", "fanart1.jpg")],
            _item.Object.ImageInfos.Select(i => i.Path));
        Assert.All(_item.Object.ImageInfos, i => Assert.True(File.Exists(i.Path)));
    }

    [Fact]
    public async Task SaveImage_MediaCanBeWritten_LeavesTheOutputEmpty()
    {
        await SaveAsync(ImageType.Primary);

        Assert.True(File.Exists(Path.Combine(_media, "poster.jpg")));
        Assert.False(Directory.Exists(_output));
    }

    [Fact]
    public void GetImages_OutputCountsMore()
    {
        Add(_media, "folder.jpg");
        Add(_media, "clearlogo.png");
        Add(_media, "fanart.jpg");
        Add(Path.Combine(_media, "extrafanart"), "fanart1.jpg");
        Assert.Equal(
            ["media/folder.jpg", "media/clearlogo.png", "media/fanart.jpg", "media/fanart1.jpg"],
            GetImages());

        Add(_output, "poster.jpg");
        Add(Path.Combine(_output, "extrafanart"), "fanart1.jpg");
        Add(Path.Combine(_output, "extrafanart"), "fanart2.jpg");
        Assert.Equal(
            ["output/poster.jpg", "media/clearlogo.png", "media/fanart.jpg", "output/fanart1.jpg", "output/fanart2.jpg"],
            GetImages());
    }

    private static FileSystemMetadata GetFile(string path)
        => new() { FullName = path, Name = Path.GetFileName(path), Extension = Path.GetExtension(path), Exists = true, IsDirectory = Directory.Exists(path), Length = 5 };

    private static void Add(string folder, string name)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, name), "image");
    }

    private string[] GetImages()
    {
        var directoryService = new Mock<IDirectoryService>();
        directoryService.Setup(i => i.GetFileSystemEntries(It.IsAny<string>()))
            .Returns((string path) => Directory.GetFileSystemEntries(path).Order().Select(GetFile).ToArray());

        return new LocalImageProvider(_fileSystem.Object).GetImages(_item.Object, directoryService.Object)
            .Select(i => (OutputFolder.Contains(i.FileInfo.FullName) ? "output/" : "media/") + i.FileInfo.Name)
            .ToArray();
    }

    private Task SaveAsync(ImageType type)
    {
        var paths = new Mock<IServerApplicationPaths>();
        paths.SetupGet(i => i.InternalMetadataPath).Returns(Path.Combine(_root, "metadata"));
        var config = new Mock<IServerConfigurationManager>();
        config.Setup(i => i.GetConfiguration("xbmcmetadata")).Returns(new XbmcMetadataOptions());
        config.SetupGet(i => i.ApplicationPaths).Returns(paths.Object);
        config.SetupGet(i => i.Configuration).Returns(new ServerConfiguration());

        return new ImageSaver(config.Object, Mock.Of<ILibraryMonitor>(), _fileSystem.Object, NullLogger.Instance)
            .SaveImage(_item.Object, new MemoryStream([1, 2, 3]), "image/jpeg", type, null, TestContext.Current.CancellationToken);
    }
}
