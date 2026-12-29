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

public sealed class BaseItemRepositoryResolutionTests : SqliteDbTestFixture
{
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryResolutionTests()
    {
        using (var context = CreateDbContext())
        {
            foreach (var (width, height) in new[] { (640, 360), (720, 480), (720, 576), (960, 720), (1280, 534), (1440, 1080), (1920, 800), (1920, 1070), (2560, 1440), (3840, 1600), (7680, 4320) })
            {
                Add(context, $"{width}x{height}", width, height);
            }

            Add(context, "unknown", null, null);
            var movie = Add(context, "versions", 720, 576);
            Add(context, "best version", 1920, 1080, primaryId: movie);

            var series = Add(context, "series", null, null, isSeries: true);
            Add(context, "episode", 1280, 720, parentId: series);
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData("480", "640x360, 720x480")]
    [InlineData("576", "720x576")]
    [InlineData("720", "1280x534, 960x720")]
    [InlineData("1080", "1440x1080, 1920x1070, 1920x800, 2560x1440, versions")]
    [InlineData("2160", "3840x1600, 7680x4320")]
    [InlineData("576,2160", "3840x1600, 720x576, 7680x4320")]
    public void Resolutions_BestVersionByWidthOrHeight(string resolutions, string expected)
        => Assert.Equal(expected, GetNames(BaseItemKind.Movie, resolutions));

    [Theory]
    [InlineData("720", "series")]
    [InlineData("1080", "")]
    public void Resolutions_SeriesByItsEpisodes(string resolutions, string expected)
        => Assert.Equal(expected, GetNames(BaseItemKind.Series, resolutions));

    private static Guid Add(JellyfinDbContext context, string name, int? width, int? height, Guid? primaryId = null, Guid? parentId = null, bool isSeries = false)
    {
        var id = Guid.NewGuid();
        context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = "MediaBrowser.Controller.Entities." + (isSeries ? "TV.Series" : parentId is null ? "Movies.Movie" : "TV.Episode"),
            Name = name,
            CleanName = name,
            SortName = name,
            Width = width,
            Height = height,
            IsFolder = isSeries,
            PrimaryVersionId = primaryId,
            PresentationUniqueKey = id.ToString("N")
        });
        if (parentId is not null)
        {
            context.AncestorIds.Add(new AncestorId { ItemId = id, ParentItemId = parentId.Value, Item = null!, ParentItem = null! });
        }

        return id;
    }

    private string GetNames(BaseItemKind kind, string resolutions)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [kind], Resolutions = resolutions.Split(',').Select(int.Parse).ToArray() };

        return string.Join(", ", _repository.GetItemList(query).Select(i => i.Name).Order(StringComparer.Ordinal));
    }
}
