using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Extensions.Json;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Dto;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;
using ItemSortBy = Jellyfin.Data.Enums.ItemSortBy;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryNfoRatingTests : SqliteDbTestFixture
{
    private const string MovieType = "MediaBrowser.Controller.Entities.Movies.Movie";

    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryNfoRatingTests()
    {
        using (var context = CreateDbContext())
        {
            AddMovie(context, "A", new ItemRating { Source = ItemRating.NfoSource, Value = 4 });
            AddMovie(context, "B", new() { Source = "imdb", Value = 1.2, Votes = 9 }, new() { Source = ItemRating.NfoSource, Value = 9.5 });
            AddMovie(context, "C", new() { Source = ItemRating.NfoSource, Value = 10 }, new() { Source = "imdb", Value = 5 });
            AddMovie(context, "D", new ItemRating { Source = "imdb", Value = 9.5 });
            AddMovie(context, "E");
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Fact]
    public void NfoRating_SortsAsNumberWithUnratedLast()
    {
        var query = Query();
        query.OrderBy = [(ItemSortBy.NfoRating, SortOrder.Descending), (ItemSortBy.SortName, SortOrder.Ascending)];

        Assert.Equal("CBADE", string.Concat(_repository.GetItemList(query).Select(i => i.Name)));
    }

    [Theory]
    [InlineData(5d, null, "BC")]
    [InlineData(null, 9.5, "AB")]
    [InlineData(10d, 10d, "C")]
    [InlineData(4d, 4d, "A")]
    public void NfoRating_FiltersInclusively(double? min, double? max, string expected)
    {
        var query = Query();
        query.MinNfoRating = min;
        query.MaxNfoRating = max;

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    private static InternalItemsQuery Query() => new() { IncludeItemTypes = [BaseItemKind.Movie] };

    private static void AddMovie(JellyfinDbContext context, string name, params ItemRating[] ratings)
    {
        var movie = new Movie
        {
            Id = Guid.NewGuid(),
            Tagline = "\"Source\":\"nfo\",\"Value\":7",
            Ratings = ratings.Length == 0 ? null : ratings
        };
        context.BaseItems.Add(new BaseItemEntity
        {
            Id = movie.Id,
            Type = MovieType,
            Name = name,
            CleanName = name,
            SortName = name,
            PresentationUniqueKey = movie.Id.ToString("N"),
            Data = JsonSerializer.Serialize(movie, typeof(Movie), JsonDefaults.Options)
        });
    }
}
