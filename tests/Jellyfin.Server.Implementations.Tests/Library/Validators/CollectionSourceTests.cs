using System;
using System.Collections.Generic;
using Emby.Server.Implementations.Library.Validators;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.Library.Validators;

public class CollectionSourceTests
{
    private readonly Dictionary<string, CollectionSource> _sources = [];

    [Fact]
    public void Add_NfoSets_KeepTheIdsApart()
    {
        // TMDb adds its own collection to the movie, which says nothing about the sets of the NFO
        var movie = Nfo(("Alien", "8091"), ("Ridley Scott", null));
        movie.SetProviderId(MetadataProvider.TmdbCollection, "8091");
        CollectionSource.Add(_sources, movie, true);
        CollectionSource.Add(_sources, Nfo(("Alien", null)), true);

        Assert.Equal("8091", _sources["Alien"].TmdbId);
        Assert.Equal(2, _sources["Alien"].ItemIds.Count);
        Assert.Null(_sources["Ridley Scott"].TmdbId);
        Assert.True(_sources["Ridley Scott"].IsAuthoritative);
    }

    [Fact]
    public void Add_DifferentIds_MostFrequentWins()
    {
        CollectionSource.Add(_sources, Nfo(("Alien", "1")), true);
        CollectionSource.Add(_sources, Nfo(("Alien", "2")), true);
        CollectionSource.Add(_sources, Nfo(("Alien", "2")), true);

        Assert.Equal("2", _sources["Alien"].TmdbId);
    }

    [Fact]
    public void Add_OnlineCollection_IsNotAuthoritative()
    {
        var movie = new Movie { Id = Guid.NewGuid(), CollectionName = "Alien Filmreihe" };
        movie.SetProviderId(MetadataProvider.TmdbCollection, "8091");
        CollectionSource.Add(_sources, movie, true);

        Assert.Equal("8091", _sources["Alien Filmreihe"].TmdbId);
        Assert.False(_sources["Alien Filmreihe"].IsAuthoritative);
    }

    [Fact]
    public void Add_NfoReadByAFormerVersion_IsNotAuthoritative()
    {
        var unread = Nfo(("Alien", null));
        unread.CollectionTmdbIds = null!;
        CollectionSource.Add(_sources, unread, true);
        CollectionSource.Add(_sources, Nfo(("Alien", null)), true);

        Assert.False(_sources["Alien"].IsAuthoritative);
    }

    [Fact]
    public void Add_WithoutOnlineCollections_KeepsThoseOfTheNfo()
    {
        var movie = new Movie { Id = Guid.NewGuid(), CollectionName = "Alien Filmreihe" };
        movie.SetProviderId(MetadataProvider.TmdbCollection, "8091");
        CollectionSource.Add(_sources, movie, false);
        CollectionSource.Add(_sources, Nfo(("Alien", null)), false);
        CollectionSource.Add(_sources, new Movie { Id = Guid.NewGuid(), CollectionName = "Studio" }, false);

        Assert.Equal(["Alien", "Studio"], _sources.Keys);
        Assert.True(_sources["Alien"].IsNamedByNfo);
    }

    [Fact]
    public void Add_SeveralLibraries_SmallestSizeCounts()
    {
        CollectionSource.Add(_sources, Nfo(("Alien", null)), false, 3);
        CollectionSource.Add(_sources, Nfo(("Alien", null)), false, 2);

        Assert.Equal(2, _sources["Alien"].MinSize);
    }

    [Fact]
    public void Add_SeriesAndMovieOfTheSameName_ShareACollection()
    {
        var series = new Series { Id = Guid.NewGuid() };
        CollectionSource.Add(_sources, series, false);
        Assert.Empty(_sources);

        IHasNfoCollections.Add(series, "Star Trek", null);
        CollectionSource.Add(_sources, series, false);
        CollectionSource.Add(_sources, Nfo(("Star Trek", null)), false);

        Assert.Equal(2, Assert.Single(_sources).Value.ItemIds.Count);
        Assert.True(_sources["Star Trek"].IsNamedByNfo);
    }

    [Fact]
    public void AddTags_OnlyCollectionTags_IgnoringCase()
    {
        var sources = new Dictionary<string, HashSet<Guid>>(StringComparer.OrdinalIgnoreCase);
        var movie = new Movie { Id = Guid.NewGuid(), Tags = ["dog", "topic-Hunde", "fav-Dietmar"] };
        var series = new Series { Id = Guid.NewGuid(), Tags = ["Topic-hunde"] };
        CollectionSource.AddTags(sources, movie);
        CollectionSource.AddTags(sources, series);

        Assert.Equal(["topic-Hunde", "fav-Dietmar"], sources.Keys);
        Assert.Equal([movie.Id, series.Id], sources["topic-Hunde"]);
        Assert.Equal([movie.Id], sources["fav-Dietmar"]);
    }

    [Fact]
    public void GetFormer_LeavesOutCollectionsNamedElsewhere()
    {
        var left = Nfo(("Kept", null));
        left.FormerCollectionNames = ["Left"];
        var stillOnline = new Movie { Id = Guid.NewGuid(), CollectionName = "Left", FormerCollectionNames = ["Left"] };
        CollectionSource.Add(_sources, left, true);
        CollectionSource.Add(_sources, stillOnline, true);

        var former = Assert.Single(CollectionSource.GetFormer(_sources, [left, stillOnline]));

        Assert.Equal("Left", former.Key);
        Assert.Equal([left.Id], former.Value);
    }

    private static Movie Nfo(params (string Name, string? TmdbId)[] sets)
    {
        var movie = new Movie { Id = Guid.NewGuid() };
        foreach (var (name, tmdbId) in sets)
        {
            movie.AddCollectionName(name, tmdbId);
        }

        return movie;
    }
}
