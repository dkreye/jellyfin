using System;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

[Collection("LibraryManagerTests")]
public class SeriesEditionTests
{
    [Theory]
    [InlineData("/s/Serie (1966) {edition-Remastered}", "Remastered")]
    [InlineData("/s/Serie (1966)", null)]
    public void GetEditionFromPath_Valid(string path, string? expected)
        => Assert.Equal(expected, new Series { Path = path }.GetEditionFromPath());

    [Fact]
    public void CreatePresentationUniqueKey_WithGrouping_MergesFoldersButNotEditions()
    {
        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(i => i.GetLibraryOptions(It.IsAny<BaseItem>()))
            .Returns(new LibraryOptions { EnableAutomaticSeriesGrouping = true });
        libraryManager.Setup(i => i.GetCollectionFolders(It.IsAny<BaseItem>())).Returns([]);

        var previous = BaseItem.LibraryManager;
        BaseItem.LibraryManager = libraryManager.Object;
        try
        {
            var standard = GetKey(null);

            Assert.Equal(standard, GetKey(null));
            Assert.NotEqual(standard, GetKey("Remastered"));
            Assert.Equal(GetKey("Remastered"), GetKey("remastered"));
            Assert.NotEqual(GetKey("Remastered"), GetKey("Original"));
        }
        finally
        {
            BaseItem.LibraryManager = previous;
        }
    }

    private static string GetKey(string? edition)
    {
        var series = new Series { Id = Guid.NewGuid(), Name = "Serie", Edition = edition, PreferredMetadataLanguage = "de" };
        series.SetProviderId(MetadataProvider.Tvdb, "77526");
        return series.CreatePresentationUniqueKey();
    }
}
