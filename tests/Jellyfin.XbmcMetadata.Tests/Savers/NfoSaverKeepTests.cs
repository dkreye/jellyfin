using System;
using System.IO;
using System.Threading.Tasks;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.IO;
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

        var config = new Mock<IServerConfigurationManager>();
        config.Setup(i => i.GetConfiguration("xbmcmetadata")).Returns(new XbmcMetadataOptions());
        config.Setup(i => i.Configuration).Returns(new ServerConfiguration());
        var library = new Mock<ILibraryManager>();
        library.Setup(i => i.GetPeople(It.IsAny<BaseItem>())).Returns([]);
        library.Setup(i => i.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions());
        IMetadataFileUpdater saver = new MovieNfoSaver(
            Mock.Of<IFileSystem>(),
            config.Object,
            library.Object,
            Mock.Of<IUserManager>(),
            Mock.Of<IUserDataManager>(),
            NullLogger<MovieNfoSaver>.Instance);

        var movie = new Movie { Path = Path.Combine(_folder, "Film.mkv"), Name = "Alt", Overview = "Online" };
        var previous = saver.GetContent(movie);
        movie.Name = "Neu";
        await saver.UpdateAsync(movie, previous, null, TestContext.Current.CancellationToken);

        Assert.Equal("<movie>\n  <title>Neu</title>\n  <eigenes>1</eigenes>\n</movie>\n", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
        Assert.Equal(path, Assert.Single(Directory.GetFiles(_folder)));
    }

    private void Create(string? name)
    {
        if (name is not null)
        {
            File.WriteAllText(Path.Combine(_folder, name), "<movie/>");
        }
    }
}
