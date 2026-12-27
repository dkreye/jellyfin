using System;
using System.IO;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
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

    private void Create(string? name)
    {
        if (name is not null)
        {
            File.WriteAllText(Path.Combine(_folder, name), "<movie/>");
        }
    }
}
