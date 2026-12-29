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

public sealed class BaseItemRepositoryVersionsTests : SqliteDbTestFixture
{
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryVersionsTests()
    {
        using (var context = CreateDbContext())
        {
            Add(context, "Movies.Movie", "Single");
            var movie = Add(context, "Movies.Movie", "Two");
            Add(context, "Movies.Movie", "Second", primaryId: movie);

            Add(context, "TV.Episode", "OnlyOne", Add(context, "TV.Series", "SeriesSingle"));
            var episode = Add(context, "TV.Episode", "EpisodeTwo", Add(context, "TV.Series", "SeriesTwo"));
            Add(context, "TV.Episode", "EpisodeSecond", primaryId: episode);
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData(BaseItemKind.Movie, null, "Single, Two")]
    [InlineData(BaseItemKind.Movie, true, "Two")]
    [InlineData(BaseItemKind.Movie, false, "Single")]
    [InlineData(BaseItemKind.Series, true, "SeriesTwo")]
    [InlineData(BaseItemKind.Series, false, "SeriesSingle")]
    [InlineData(BaseItemKind.Episode, true, "EpisodeTwo")]
    public void HasMultipleVersions_FindsThePrimaryOne(BaseItemKind kind, bool? hasMultipleVersions, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [kind], HasMultipleVersions = hasMultipleVersions };

        Assert.Equal(expected, string.Join(", ", _repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    private static Guid Add(JellyfinDbContext context, string type, string name, Guid? seriesId = null, Guid? primaryId = null)
    {
        var id = Guid.NewGuid();
        context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = "MediaBrowser.Controller.Entities." + type,
            Name = name,
            CleanName = name,
            SortName = name,
            SeriesId = seriesId,
            PrimaryVersionId = primaryId,
            PresentationUniqueKey = id.ToString("N")
        });
        return id;
    }
}
