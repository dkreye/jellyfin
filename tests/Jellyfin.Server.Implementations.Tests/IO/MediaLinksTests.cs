using System;
using System.IO;
using System.Linq;
using Emby.Server.Implementations.IO;
using MediaBrowser.Controller;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.IO;

public sealed class MediaLinksTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory().FullName;

    private readonly ManagedFileSystem _fileSystem;

    public MediaLinksTests()
    {
        foreach (var library in new[] { "A", "B" })
        {
            Write($"config/root/default/{library}/movies.collection", string.Empty);
            Write($"config/root/default/{library}/{library}.mblink", GetPath(library));
        }

        Write("A/Film (2000)/Film (2000).mkv", "film");
        Write("A/Film (2000)/Film (2000).nfo", "nfo");
        Write("A/Doku (2010)/Doku (2010).mkv", "doku");

        var paths = new Mock<IServerApplicationPaths>();
        paths.Setup(i => i.DataPath).Returns(GetPath("config/data"));
        paths.Setup(i => i.TempDirectory).Returns(GetPath("temp"));
        paths.Setup(i => i.DefaultUserViewsPath).Returns(GetPath("config/root/default"));
        _fileSystem = new ManagedFileSystem(NullLogger<ManagedFileSystem>.Instance, paths.Object, []);
    }

    public void Dispose()
        => Directory.Delete(_root, true);

    [Theory]
    [InlineData("")]
    [InlineData("Film (2000)")]
    [InlineData("A/Film (2000)/\r\n")]
    [InlineData("../A/Film (2000)")]
    [InlineData("..\\A\\Film (2000)")]
    public void Folder_HasTheFilesOfTheTarget(string content)
    {
        Write("B/Film (2000).link", content);

        var entry = Assert.Single(_fileSystem.GetFileSystemEntries(GetPath("B")));

        Assert.True(entry.IsDirectory);
        Assert.Equal("Film (2000)", entry.Name);
        Assert.Equal(["Film (2000).mkv", "Film (2000).nfo"], _fileSystem.GetFiles(entry.FullName).Select(i => i.Name).Order());
    }

    [Fact]
    public void Folder_TargetMoved_KeepsItsPath()
    {
        Write("B/Film (2000).link", string.Empty);
        var before = Assert.Single(_fileSystem.GetFileSystemEntries(GetPath("B"))).FullName;

        Directory.CreateDirectory(GetPath("A/F"));
        Directory.Move(GetPath("A/Film (2000)"), GetPath("A/F/Film (2000)"));

        // Right after the paths were listed
        var after = Assert.Single(_fileSystem.GetFileSystemEntries(GetPath("B"))).FullName;
        Assert.Equal(before, after);
        Assert.Equal(GetPath("A/F/Film (2000)"), new FileInfo(after).LinkTarget);
    }

    [Theory]
    [InlineData("Doku (2010).mkv")]
    [InlineData("Doku (2010)/Doku (2010).mkv")]
    [InlineData("../../A/Doku (2010)/Doku (2010).mkv")]
    public void File_IsNextToItsLink(string content)
    {
        Write("B/featurettes/Extra.mkv.link", content);
        var path = GetPath("B/featurettes/Extra.mkv");

        var entry = Assert.Single(_fileSystem.GetFiles(GetPath("B/featurettes")));

        Assert.Equal((path, "Extra.mkv", ".mkv", 4L, true), (entry.FullName, entry.Name, entry.Extension, entry.Length, entry.Exists));
        Assert.True(_fileSystem.FileExists(path));
        Assert.Equal(path, _fileSystem.GetFileSystemInfo(path).FullName);
        Assert.Equal(GetPath("A/Doku (2010)/Doku (2010).mkv"), _fileSystem.GetContentPath(path));
    }

    [Theory]
    [InlineData("Fehlt")]
    [InlineData("Doppelt.mkv")]
    [InlineData("../temp/x.mkv")]
    [InlineData("..")]
    public void WithoutOneTargetInALibrary_IsIgnored(string content)
    {
        Write("A/1/Doppelt.mkv", "1");
        Write("A/2/Doppelt.mkv", "2");
        Write("temp/x.mkv", "x");
        Write("B/X/Name.mkv.link", content);

        Assert.Empty(_fileSystem.GetFileSystemEntries(GetPath("B/X")));
    }

    [Fact]
    public void FoldersThatLinkEachOther_End()
    {
        Write("A/Film (2000)/Zurück.link", "../../B/Ordner");
        Write("A/Film (2000)/featurettes/Doku.mkv.link", "../../Doku (2010)/Doku (2010).mkv");
        Write("B/Ordner/Film (2000).link", string.Empty);

        var film = Assert.Single(_fileSystem.GetFileSystemEntries(GetPath("B/Ordner"))).FullName;

        Assert.DoesNotContain(_fileSystem.GetFileSystemEntries(film), i => i.Name.StartsWith("Zurück", StringComparison.Ordinal));
        var extra = Assert.Single(_fileSystem.GetFiles(Path.Combine(film, "featurettes")));
        Assert.Equal(GetPath("A/Doku (2010)/Doku (2010).mkv"), _fileSystem.GetContentPath(extra.FullName));
    }

    [Fact]
    public void RealFile_ComesFirst()
    {
        Write("B/Doku (2010).mkv.link", string.Empty);
        Write("B/Doku (2010).mkv", "eigene");

        Assert.Equal(6, Assert.Single(_fileSystem.GetFiles(GetPath("B"))).Length);
        Assert.Equal(GetPath("B/Doku (2010).mkv"), _fileSystem.GetContentPath(GetPath("B/Doku (2010).mkv")));
        Assert.False(_fileSystem.DeleteLink(GetPath("B/Doku (2010).mkv")));
    }

    [Fact]
    public void Delete_KeepsTheTarget()
    {
        Write("B/Film (2000).link", string.Empty);
        Write("B/Doku (2010).mkv.link", string.Empty);

        foreach (var entry in _fileSystem.GetFileSystemEntries(GetPath("B")).ToList())
        {
            Assert.True(_fileSystem.DeleteLink(entry.FullName));
        }

        Assert.Empty(Directory.EnumerateFileSystemEntries(GetPath("B")));
        Assert.True(File.Exists(GetPath("A/Film (2000)/Film (2000).mkv")));
        Assert.True(File.Exists(GetPath("A/Doku (2010)/Doku (2010).mkv")));
        Assert.False(_fileSystem.DeleteLink(GetPath("A/Film (2000)")));
    }

    [Fact]
    public void DeletedLinks_AreStillKnown()
    {
        Write("B/Film (2000).link", string.Empty);
        Write("B/Doku (2010).mkv.link", string.Empty);
        Write("B/Eigene.mkv", "eigene");
        var paths = _fileSystem.GetFileSystemEntries(GetPath("B")).Select(i => i.FullName).ToList();
        var film = Path.Combine(paths.Single(i => Path.GetFileName(i) == "Film (2000)"), "Film (2000).mkv");

        Directory.Delete(GetPath("B"), true);

        Assert.True(_fileSystem.IsFromLink(film));
        Assert.True(_fileSystem.IsFromLink(GetPath("B/Doku (2010).mkv")));
        Assert.False(_fileSystem.IsFromLink(GetPath("B/Eigene.mkv")));
    }

    private string GetPath(string path)
        => Path.Combine(_root, path);

    private void Write(string path, string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(GetPath(path))!);
        File.WriteAllText(GetPath(path), content);
    }
}
