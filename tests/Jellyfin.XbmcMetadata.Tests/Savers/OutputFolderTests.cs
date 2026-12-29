using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.IO;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.XbmcMetadata;
using Moq;
using Xunit;

namespace Jellyfin.XbmcMetadata.Tests.Savers;

public sealed class OutputFolderTests : IDisposable
{
    private const string Original = "<movie>\n  <title>Alt</title>\n</movie>\n";

    private readonly string _folder = Directory.CreateTempSubdirectory("nfooutput").FullName;
    private readonly string _output;
    private readonly string _path;
    private readonly string _outputPath;

    public OutputFolderTests()
    {
        _output = Path.Combine(_folder, "output");
        _path = Path.Combine(_folder, "media", "Film", "Film.nfo");
        _outputPath = Path.Join(_output, _path[Path.GetPathRoot(_path)!.Length..]);
        Directory.CreateDirectory(_output);
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, Original);
        Environment.SetEnvironmentVariable(OutputFolder.FolderVariable, _output);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        Environment.SetEnvironmentVariable(OutputFolder.FolderVariable, null);
        File.SetAttributes(_path, FileAttributes.Normal);
        Directory.Delete(_folder, true);
    }

    [Fact]
    public async Task ReadOnly_ChangesOnlyTheOutput()
    {
        File.SetAttributes(_path, FileAttributes.ReadOnly);
        var saver = NfoSaverKeepTests.CreateMovieSaver();
        var movie = new Movie { Path = Path.ChangeExtension(_path, ".mkv"), Name = "Film" };

        Assert.True(saver.HasWritableFile(movie));
        Assert.Equal(_path, OutputFolder.GetReadPath(_path));

        // The second change must not undo the first one
        await saver.AddCollectionAsync(movie, "Eins", Token);
        await saver.AddCollectionAsync(movie, "Zwei", Token);

        Assert.Equal(Original, await File.ReadAllTextAsync(_path, Token));
        Assert.Equal(
            "<movie>\n  <title>Alt</title>\n  <set>\n    <name>Eins</name>\n  </set>\n  <set>\n    <name>Zwei</name>\n  </set>\n</movie>\n",
            await File.ReadAllTextAsync(_outputPath, Token));
        Assert.Equal(_outputPath, OutputFolder.GetReadPath(_path));

        File.SetAttributes(_outputPath, FileAttributes.ReadOnly);
        Assert.False(saver.HasWritableFile(movie));

        File.Delete(_outputPath);
        Assert.Equal(_path, OutputFolder.GetReadPath(_path));
        Assert.True(saver.HasWritableFile(movie));
    }

    [Fact]
    public async Task Writable_ChangesTheOriginal()
    {
        await NfoSaverKeepTests.CreateMovieSaver().AddCollectionAsync(new Movie { Path = Path.ChangeExtension(_path, ".mkv"), Name = "Film" }, "Eins", Token);

        Assert.Contains("Eins", await File.ReadAllTextAsync(_path, Token), StringComparison.Ordinal);
        Assert.Empty(Directory.GetFileSystemEntries(_output));
    }

    [Fact]
    public void WithoutFolder_ReadOnlyStays()
    {
        Directory.Delete(_output);
        File.SetAttributes(_path, FileAttributes.ReadOnly);

        Assert.Null(OutputFolder.GetPath(_path));
        Assert.False(NfoSaverKeepTests.CreateMovieSaver().HasWritableFile(new Movie { Path = Path.ChangeExtension(_path, ".mkv") }));
    }

    [Fact]
    public void LinkedFolder_HasTheSameOutput()
    {
        var link = Path.Combine(_folder, "link");
        Directory.CreateSymbolicLink(link, Path.GetDirectoryName(_path)!);

        Assert.Equal(_outputPath, OutputFolder.GetPath(Path.Combine(link, "Film.nfo")));
    }

    [Fact]
    public void GetNfo_ReadsTheOutput()
    {
        var directoryService = new Mock<IDirectoryService>();
        directoryService.Setup(i => i.GetFile(It.IsAny<string>())).Returns((string path) => new FileSystemMetadata { FullName = path, Exists = true });
        Assert.Equal(_path, directoryService.Object.GetNfo(_path)?.FullName);

        Directory.CreateDirectory(Path.GetDirectoryName(_outputPath)!);
        File.WriteAllText(_outputPath, Original);
        Assert.Equal(_outputPath, directoryService.Object.GetNfo(_path)?.FullName);
    }
}
