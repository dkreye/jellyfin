using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Providers.Manager;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.Manager;

public class UnmatchedItemTests
{
    [Fact]
    public void Reset_Movie()
    {
        var movie = new Movie
        {
            Path = "/media/Mein Film (2001) {edition-Director's Cut}.mkv",
            Name = "Wrong",
            Overview = "wrong",
            Genres = ["Drama"],
            Tags = ["online", "topic-Hunde"],
            Edition = "Director's Cut",
            IsLocked = true,
            Ratings = [new ItemRating { Source = "imdb", Value = 5 }, new ItemRating { Source = ItemRating.NfoSource, Value = 9 }],
            CollectionName = "Online"
        };
        movie.SetProviderId(MetadataProvider.Tmdb, "1");

        Reset(movie);

        Assert.Equal("Mein Film", movie.Name);
        Assert.Equal(2001, movie.ProductionYear);
        Assert.Null(movie.Overview);
        Assert.Empty(movie.Genres);
        Assert.Equal(["topic-Hunde"], movie.Tags);
        Assert.Equal("Director's Cut", movie.Edition);
        Assert.False(movie.IsLocked);
        Assert.Equal(9, Assert.Single(movie.Ratings).Value);
        Assert.Empty(movie.ProviderIds);
        Assert.Null(movie.CollectionName);
        Assert.Equal(["Online"], movie.FormerCollectionNames);
    }

    [Fact]
    public void Reset_KeepsLockedFieldsAndCollectionsOfTheNfo()
    {
        var movie = new Movie { Path = "/media/Film.mkv", Name = "Mine", Overview = "mine", LockedFields = [MetadataField.Name, MetadataField.Overview] };
        movie.AddCollectionName("Favorites");

        Reset(movie);

        Assert.Equal("Mine", movie.Name);
        Assert.Equal("mine", movie.Overview);
        Assert.Equal(["Favorites"], movie.CollectionNames);
        Assert.Empty(movie.FormerCollectionNames);
    }

    [Fact]
    public void Reset_BoxSet_KeepsName()
    {
        var boxSet = new BoxSet { Path = "/config/data/collections/303 [boxset]", Name = "303", Overview = "wrong" };
        boxSet.SetProviderId(MetadataProvider.Tmdb, "404960");

        Reset(boxSet);

        Assert.Equal("303", boxSet.Name);
        Assert.Null(boxSet.Overview);
        Assert.Empty(boxSet.ProviderIds);
    }

    [Fact]
    public void Reset_SeasonAndEpisode()
    {
        var season = new Season { Path = "/media/Serie/Season 01", Name = "Wrong", IndexNumber = 1 };
        var episode = new Episode { Path = "/media/Serie/Season 01/Serie S01E01.mkv", Name = "Wrong", IndexNumber = 1 };

        Reset(season);
        Reset(episode);

        Assert.Equal("Season 1", season.Name);
        Assert.Equal("Serie S01E01", episode.Name);
        Assert.Equal(1, episode.IndexNumber);
    }

    private static void Reset(BaseItem item)
    {
        var library = new Mock<ILibraryManager>();
        library.Setup(i => i.ParseName("Mein Film (2001)")).Returns(new ItemLookupInfo { Name = "Mein Film", Year = 2001 });
        UnmatchedItem.Reset(item, library.Object, i => "Season " + i.IndexNumber);
    }
}
