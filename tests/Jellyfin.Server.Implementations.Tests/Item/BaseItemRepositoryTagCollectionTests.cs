using System;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;
using LinkedChildType = Jellyfin.Database.Implementations.Entities.LinkedChildType;

namespace Jellyfin.Server.Implementations.Tests.Item;

/// <summary>
/// Where movies are grouped into collections, those made from a tag must not take the place of their movies.
/// </summary>
public sealed class BaseItemRepositoryTagCollectionTests : SqliteDbTestFixture
{
    private const string MovieType = "MediaBrowser.Controller.Entities.Movies.Movie";
    private const string BoxSetType = "MediaBrowser.Controller.Entities.Movies.BoxSet";

    private readonly Guid _tagged = Guid.NewGuid();
    private readonly Guid _taggedInSet = Guid.NewGuid();
    private readonly Guid _set = Guid.NewGuid();
    private readonly Guid _topic = Guid.NewGuid();
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryTagCollectionTests()
    {
        using (var context = CreateDbContext())
        {
            context.BaseItems.AddRange(
                Entity(_tagged, MovieType, "/media/a.mkv"),
                Entity(_taggedInSet, MovieType, "/media/b.mkv"),
                Entity(_set, BoxSetType, "/data/collections/Alien [boxset]"),
                Entity(_topic, BoxSetType, "/data/collections/topic-Hunde" + TagCollection.PathSuffix));
            context.LinkedChildren.AddRange(Link(_topic, _tagged, 0), Link(_topic, _taggedInSet, 1), Link(_set, _taggedInSet, 0));
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetItemList_GroupedIntoCollections_IgnoresTagCollections(bool byType)
    {
        var items = _repository.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.Movie],
            CollapseBoxSetItems = true,
            CollapseBoxSetItemTypes = byType ? [BaseItemKind.Movie] : [],
            Recursive = true
        });

        Assert.Equal(new[] { _tagged, _set }.Order(), items.Select(i => i.Id).Order());
    }

    private static BaseItemEntity Entity(Guid id, string type, string path)
    {
        var name = id.ToString("N");
        return new BaseItemEntity
        {
            Id = id,
            Type = type,
            Path = path,
            Name = name,
            CleanName = name,
            SortName = name,
            PresentationUniqueKey = name,
            IsFolder = type == BoxSetType
        };
    }

    private static LinkedChildEntity Link(Guid parent, Guid child, int sortOrder)
        => new() { ParentId = parent, ChildId = child, ChildType = LinkedChildType.Manual, SortOrder = sortOrder };
}
