using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.MediaInfo;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

public class MovieTests
{
    [Theory]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000) {edition-Final Cut} - 528p.mkv", false, "Final Cut")]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000).mkv", false, "Final Cut")]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000).mkv", true, null)]
    [InlineData("/m/Film (2000) {Edition-(Open Matte 4x3)}/a.mkv", false, "(Open Matte 4x3)")]
    [InlineData("/m/Film (2000)/Film (2000).mkv", false, null)]
    public void GetEditionFromPath_Valid(string path, bool isInMixedFolder, string? expected)
    {
        var mediaSourceManager = new Mock<IMediaSourceManager>();
        mediaSourceManager.Setup(x => x.GetPathProtocol(It.IsAny<string>())).Returns(MediaProtocol.File);
        MediaBrowser.Controller.Entities.BaseItem.MediaSourceManager = mediaSourceManager.Object;

        Assert.Equal(expected, new Movie { Path = path, IsInMixedFolder = isInMixedFolder }.GetEditionFromPath());
    }

    [Fact]
    public void MergeCollections_TmdbDoesNotMixWithNfo()
    {
        var nfo = Named("A", "B");
        nfo.MergeCollections(new Movie { CollectionName = "TMDb" }, false, false);

        Assert.Equal(["A", "B"], nfo.GetCollectionNames());
    }

    [Fact]
    public void MergeCollections_WithoutNfoSets_UsesTmdb()
    {
        var movie = new Movie();
        movie.MergeCollections(new Movie { CollectionName = "TMDb" }, false, false);

        Assert.Equal(["TMDb"], movie.GetCollectionNames());
    }

    [Fact]
    public void MergeCollections_PreferringNfo_ReplacesTheStoredOnes()
    {
        var movie = new Movie { CollectionName = "Stored" };
        var nfo = Named("A");
        nfo.AddCollectionName("B", "8091");
        movie.MergeCollections(nfo, false, true);

        Assert.Equal(["A", "B"], movie.GetCollectionNames());
        Assert.Equal("8091", movie.CollectionTmdbIds["B"]);
    }

    [Fact]
    public void MergeCollections_PreferringNfoWithoutSets_KeepsTheStoredOnes()
    {
        var movie = Named("A");
        movie.MergeCollections(new Movie { CollectionName = "TMDb" }, false, true);

        Assert.Equal(["A"], movie.GetCollectionNames());
    }

    [Fact]
    public void MergeCollections_Replacing_DropsFormerNames()
    {
        var movie = Named("A", "B");
        movie.MergeCollections(Named("C"), true, true);

        Assert.Equal(["C"], movie.GetCollectionNames());
    }

    [Fact]
    public void GetCollectionsForNfo_WritesTmdbOnlyIfWanted()
    {
        var movie = new Movie { CollectionName = "Alien Filmreihe" };
        movie.SetProviderId(MetadataProvider.TmdbCollection, "8091");

        Assert.Empty(movie.GetCollectionsForNfo(false));
        Assert.Equal([("Alien Filmreihe", "8091")], movie.GetCollectionsForNfo(true));

        movie.AddCollectionName("Ridley Scott");
        Assert.Equal([("Ridley Scott", null)], movie.GetCollectionsForNfo(false));
    }

    [Fact]
    public void GetCollectionsForNfo_AlwaysWritesThatOfAPlugin()
        => Assert.Equal([("Studio", null)], new Movie { CollectionName = "Studio" }.GetCollectionsForNfo(false));

    [Fact]
    public void AddCollectionName_SameNameTwice_KeepsTheId()
    {
        var movie = Named("Lubed");
        movie.AddCollectionName("LUBED", "1110272");

        Assert.Equal([("Lubed", "1110272")], movie.GetCollectionsForNfo(false));
    }

    [Fact]
    public void ReplaceOnlineCollection_KeepsOwnOnes()
    {
        var movie = Named("Falsch", "Favoriten");
        OnlineCollection.Replace(movie, new OnlineCollection("falsch", null), new OnlineCollection("Richtig", null));

        Assert.Equal(["Favoriten", "Richtig"], movie.CollectionNames);
        Assert.Equal("Favoriten", movie.CollectionName);
        Assert.Equal(["Falsch"], movie.FormerCollectionNames);
    }

    private static Movie Named(params string[] names)
    {
        var movie = new Movie();
        foreach (var name in names)
        {
            movie.AddCollectionName(name);
        }

        return movie;
    }
}
