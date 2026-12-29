using System;
using System.Linq;
using System.Text.Json;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Extensions.Json;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryEditionTests : SqliteDbTestFixture
{
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryEditionTests()
    {
        using (var context = CreateDbContext())
        {
            foreach (var (name, edition) in new[] { ("A", null), ("B", "Director's Cut"), ("C", "Final Cut"), ("D", "Überlänge"), ("E", "4K \"Remaster\""), ("F", string.Empty) })
            {
                var id = Guid.NewGuid();
                context.BaseItems.Add(new BaseItemEntity
                {
                    Id = id,
                    Type = "MediaBrowser.Controller.Entities.Movies.Movie",
                    Name = name,
                    CleanName = name,
                    SortName = name,
                    PresentationUniqueKey = id.ToString("N"),
                    Data = JsonSerializer.Serialize(new Movie { Edition = edition, CollectionNames = ["Remaster Cut"] }, JsonDefaults.Options)
                });
            }

            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData(null, "cut", "BC")]
    [InlineData(null, "DIRECTOR'S", "B")]
    [InlineData(null, " über ", "D")]
    [InlineData(null, "\"remaster", "E")]
    [InlineData(null, "%", "")]
    [InlineData(null, " ", "ABCDEF")]
    [InlineData(true, null, "BCDE")]
    [InlineData(false, null, "AF")]
    [InlineData(true, "final", "C")]
    public void Edition_IsFoundByAPart(bool? hasEdition, string? contains, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], HasEdition = hasEdition, EditionContains = contains };

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }
}
