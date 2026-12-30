using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.XbmcMetadata.Providers;
using MediaBrowser.XbmcMetadata.Savers;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.XbmcMetadata.Tests.Savers;

public sealed class NfoSaverKeepTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("nfosaver").FullName;

    public void Dispose() => Directory.Delete(_folder, true);

    [Theory]
    [InlineData(null, false)]
    [InlineData("Film.nfo", true)]
    [InlineData("movie.nfo", true)]
    [InlineData("Other.nfo", false)]
    public void HasFileToKeep_Movie_AnyNfoOfTheMovieCounts(string? existing, bool expected)
    {
        Create(existing);
        IMetadataFileSaver saver = new MovieNfoSaver(
            Mock.Of<IFileSystem>(),
            Mock.Of<IServerConfigurationManager>(),
            Mock.Of<ILibraryManager>(),
            Mock.Of<IUserManager>(),
            Mock.Of<IUserDataManager>(),
            NullLogger<MovieNfoSaver>.Instance);

        Assert.Equal(expected, saver.HasFileToKeep(new Movie { Path = Path.Combine(_folder, "Film.mkv") }));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("tvshow.nfo", true)]
    public void HasFileToKeep_Series(string? existing, bool expected)
    {
        Create(existing);
        IMetadataFileSaver saver = new SeriesNfoSaver(
            Mock.Of<IFileSystem>(),
            Mock.Of<IServerConfigurationManager>(),
            Mock.Of<ILibraryManager>(),
            Mock.Of<IUserManager>(),
            Mock.Of<IUserDataManager>(),
            NullLogger<SeriesNfoSaver>.Instance);

        Assert.Equal(expected, saver.HasFileToKeep(new Series { Path = _folder }));
    }

    [Theory]
    [InlineData("movie.nfo")]
    [InlineData("Film.nfo")]
    public async Task UpdateAsync_ChangesTheFileThatIsRead(string existing)
    {
        var path = Path.Combine(_folder, existing);
        await File.WriteAllTextAsync(path, "<movie>\n  <title>Alt</title>\n  <eigenes>1</eigenes>\n</movie>\n", TestContext.Current.CancellationToken);

        var saver = CreateMovieSaver();
        var movie = new Movie { Path = Path.Combine(_folder, "Film.mkv"), Name = "Alt", Overview = "Online" };
        var previous = saver.GetContent(movie);
        movie.Name = "Neu";
        await saver.UpdateAsync(movie, previous, null, TestContext.Current.CancellationToken);

        Assert.Equal("<movie>\n  <title>Neu</title>\n  <eigenes>1</eigenes>\n</movie>\n", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
        Assert.Equal(path, Assert.Single(Directory.GetFiles(_folder)));
    }

    [Fact]
    public async Task AddCollectionAsync_ExistingFile_OnlyChangesTheFile()
    {
        var path = Path.Combine(_folder, "movie.nfo");
        await File.WriteAllTextAsync(path, "<movie>\n  <title>Film</title>\n</movie>\n", TestContext.Current.CancellationToken);
        var movie = new Movie { Path = Path.Combine(_folder, "Film.mkv"), Name = "Anders", CollectionName = "Reihe" };
        movie.SetProviderId(MetadataProvider.TmdbCollection, "5");

        Assert.False(await CreateMovieSaver().AddCollectionAsync(movie, "Studio", TestContext.Current.CancellationToken));

        Assert.Empty(movie.CollectionNames);
        Assert.Equal(
            "<movie>\n  <title>Film</title>\n  <set tmdbcolid=\"5\">\n    <name>Reihe</name>\n  </set>\n  <set>\n    <name>Studio</name>\n  </set>\n</movie>\n",
            await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddCollectionAsync_NoFile_WritesIt()
    {
        var movie = new MovieWithoutStreams { Path = Path.Combine(_folder, "Film.mkv"), Name = "Film", ForcedSortName = "Film", CollectionNames = ["Reihe"] };

        Assert.True(await CreateMovieSaver().AddCollectionAsync(movie, "Studio", TestContext.Current.CancellationToken));

        Assert.Equal(["Reihe", "Studio"], movie.CollectionNames);
        var sets = XElement.Load(Path.Combine(_folder, "Film.nfo")).Elements("set").Select(i => i.Value);
        Assert.Equal(["Reihe", "Studio"], sets);
    }

    [Theory]
    [InlineData(false, "false")]
    [InlineData(true, "true")]
    public async Task SaveAsync_NewFile_AlwaysSaysWhetherItMayBeMatched(bool isUnmatched, string expected)
    {
        var movie = new MovieWithoutStreams { Path = Path.Combine(_folder, "Film.mkv"), Name = "Film", ForcedSortName = "Film", IsUnmatched = isUnmatched };

        var saver = CreateMovieSaver();
        await saver.SaveAsync(movie, TestContext.Current.CancellationToken);

        Assert.Equal(expected, Assert.Single(XElement.Load(Path.Combine(_folder, "Film.nfo")).Elements("nomatch")).Value);

        // Would otherwise get into existing files
        Assert.Equal(isUnmatched ? 1 : 0, saver.GetContent(movie).Elements("nomatch").Count());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task OwnChange_IsOnlyKnownIfTheFileWasReadBefore(bool wasRead)
    {
        var path = Path.Combine(_folder, "Film.nfo");
        await File.WriteAllTextAsync(path, "<movie>\n  <title>Alt</title>\n</movie>\n", TestContext.Current.CancellationToken);
        File.SetLastWriteTimeUtc(path, new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        var before = wasRead ? File.GetLastWriteTimeUtc(path).Ticks : 5;

        var saver = CreateMovieSaver();
        var movie = new Movie { Path = Path.Combine(_folder, "Film.mkv"), Name = "Alt", NfoTicks = before };
        var previous = saver.GetContent(movie);
        movie.Name = "Neu";
        await saver.UpdateAsync(movie, previous, null, TestContext.Current.CancellationToken);
        Assert.Equal(wasRead ? File.GetLastWriteTimeUtc(path).Ticks : before, movie.NfoTicks);

        // The item gets the collection when the file is read
        var known = movie.NfoTicks;
        await saver.AddCollectionAsync(movie, "Studio", TestContext.Current.CancellationToken);
        Assert.Equal(known, movie.NfoTicks);
    }

    [Theory]
    [InlineData(null, 0, 0, false, true)]
    [InlineData(null, 0, 2, true, false)]
    [InlineData(null, 0, null, false, true)]
    [InlineData(0, 0, 0, false, true)]
    [InlineData(0, 0, 1, true, false)]
    [InlineData(0, 0, -9, true, false)]
    [InlineData(0, 0, null, false, true)]
    public void HasChanged_AnyOtherTimeCounts(int? readMinutes, int savedMinutes, int? fileMinutes, bool expected, bool isKnownAfterwards)
    {
        var time = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        long? GetTicks(int? minutes) => minutes is null ? null : time.AddMinutes(minutes.Value).Ticks;
        var file = fileMinutes is null ? null : new FileSystemMetadata { Exists = true, LastWriteTimeUtc = time.AddMinutes(fileMinutes.Value) };
        var directoryService = new Mock<IDirectoryService>();
        directoryService.Setup(i => i.GetFile(It.IsAny<string>())).Returns((string path) => path.EndsWith("Film.nfo", StringComparison.Ordinal) ? file : null);
        var fileSystem = new Mock<IFileSystem>();
        fileSystem.Setup(i => i.GetLastWriteTimeUtc(It.IsAny<FileSystemMetadata>())).Returns((FileSystemMetadata i) => i.LastWriteTimeUtc);
        var provider = new MovieNfoProvider(
            NullLogger<MovieNfoProvider>.Instance,
            fileSystem.Object,
            Mock.Of<IConfigurationManager>(),
            Mock.Of<IProviderManager>(),
            Mock.Of<IUserManager>(),
            Mock.Of<IUserDataManager>(),
            directoryService.Object);
        var read = GetTicks(readMinutes);
        var movie = new Movie { Path = Path.Combine(_folder, "Film.mkv"), DateLastSaved = time.AddMinutes(savedMinutes), NfoTicks = read };

        Assert.Equal(expected, provider.HasChanged(movie, directoryService.Object));
        Assert.Equal(isKnownAfterwards ? GetTicks(fileMinutes) ?? 0 : read, movie.NfoTicks);
    }

    [Fact]
    public async Task AddCollectionAsync_CannotWrite_ItemUnchanged()
    {
        // A file in place of the folder
        await File.WriteAllTextAsync(Path.Combine(_folder, "Datei"), string.Empty, TestContext.Current.CancellationToken);
        var movie = new MovieWithoutStreams { Path = Path.Combine(_folder, "Datei", "Film.mkv"), Name = "Film", ForcedSortName = "Film" };

        await Assert.ThrowsAnyAsync<IOException>(() => CreateMovieSaver().AddCollectionAsync(movie, "Studio", TestContext.Current.CancellationToken));

        Assert.Empty(movie.CollectionNames);
    }

    internal static IMetadataFileUpdater CreateMovieSaver()
    {
        var config = new Mock<IServerConfigurationManager>();
        config.Setup(i => i.GetConfiguration("xbmcmetadata")).Returns(new XbmcMetadataOptions());
        config.Setup(i => i.Configuration).Returns(new ServerConfiguration());
        var library = new Mock<ILibraryManager>();
        library.Setup(i => i.GetPeople(It.IsAny<BaseItem>())).Returns([]);
        library.Setup(i => i.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions { AutomaticallyAddToCollection = true });
        return new MovieNfoSaver(
            Mock.Of<IFileSystem>(),
            config.Object,
            library.Object,
            Mock.Of<IUserManager>(),
            Mock.Of<IUserDataManager>(),
            NullLogger<MovieNfoSaver>.Instance);
    }

    private void Create(string? name)
    {
        if (name is not null)
        {
            File.WriteAllText(Path.Combine(_folder, name), "<movie/>");
        }
    }

    private sealed class MovieWithoutStreams : Movie
    {
        public override IReadOnlyList<MediaStream> GetMediaStreams() => [];
    }
}
