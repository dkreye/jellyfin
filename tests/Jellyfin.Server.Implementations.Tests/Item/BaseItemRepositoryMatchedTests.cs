using System;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryMatchedTests : SqliteDbTestFixture
{
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryMatchedTests()
    {
        using (var context = CreateDbContext())
        {
            AddMovie(context, "A", "Tmdb");
            AddMovie(context, "B", "ThePornDB");
            AddMovie(context, "C");
            AddMovie(context, "D", "TmdbCollection");
            AddMovie(context, "E", "Imdb", "TmdbCollection");
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData(null, "ABCDE")]
    [InlineData(true, "ABE")]
    [InlineData(false, "CD")]
    public void IsMatched_CountsTheIdsOfAllProviders(bool? isMatched, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], IsMatched = isMatched };

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    private static void AddMovie(JellyfinDbContext context, string name, params string[] providers)
    {
        var id = Guid.NewGuid();
        var item = new BaseItemEntity
        {
            Id = id,
            Type = "MediaBrowser.Controller.Entities.Movies.Movie",
            Name = name,
            CleanName = name,
            SortName = name,
            PresentationUniqueKey = id.ToString("N")
        };
        item.Provider = providers.Select(i => new BaseItemProvider { ItemId = id, Item = item, ProviderId = i, ProviderValue = "1" }).ToList();
        context.BaseItems.Add(item);
    }
}
