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

/// <summary>
/// A query for a list of ids that also names a library must answer with the ids of that library only.
/// </summary>
public sealed class BaseItemRepositoryLibraryScopeTests : SqliteDbTestFixture
{
    private const string MovieType = "MediaBrowser.Controller.Entities.Movies.Movie";
    private const string FolderType = "MediaBrowser.Controller.Entities.Folder";

    private readonly BaseItemRepository _repository;
    private readonly User _user = new("test", "auth-provider", "reset-provider");
    private readonly Guid _movies = Guid.NewGuid();
    private readonly Guid _shorts = Guid.NewGuid();
    private readonly Guid _fanEdits = Guid.NewGuid();
    private readonly Guid _movie = Guid.NewGuid();
    private readonly Guid _short = Guid.NewGuid();
    private readonly Guid _fanEdit = Guid.NewGuid();

    public BaseItemRepositoryLibraryScopeTests()
    {
        using (var context = CreateDbContext())
        {
            context.Users.Add(_user);
            foreach (var folder in new[] { _movies, _shorts, _fanEdits })
            {
                context.BaseItems.Add(new BaseItemEntity { Id = folder, Type = FolderType, Name = "Folder", IsFolder = true });
            }

            AddMovie(context, _movie, _movies);
            AddMovie(context, _short, _shorts);
            AddMovie(context, _fanEdit, _fanEdits);
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ItemIds_WithTopParents_StayInTheLibrary(bool withUser, bool withType)
    {
        var query = Query(withUser, withType);
        query.TopParentIds = [_movies, _shorts];

        Assert.Equal(Expected(_movie, _short), _repository.GetItemList(query).Select(i => i.Id).Order());
        Assert.Equal(Expected(_movie, _short), _repository.GetItemIdsList(query).Order());
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void ItemIds_WithAncestors_StayInTheLibrary(bool withUser, bool withType)
    {
        var query = Query(withUser, withType);
        query.AncestorIds = [_movies, _shorts];

        Assert.Equal(Expected(_movie, _short), _repository.GetItemList(query).Select(i => i.Id).Order());
        Assert.Equal(Expected(_movie, _short), _repository.GetItemIdsList(query).Order());
    }

    private static Guid[] Expected(params Guid[] ids) => ids.Order().ToArray();

    private InternalItemsQuery Query(bool withUser, bool withType)
        => new(withUser ? _user : null)
        {
            ItemIds = [_movie, _short, _fanEdit],
            IncludeItemTypes = withType ? [BaseItemKind.Movie] : [],
            Recursive = true,
            EnableTotalRecordCount = false,
            CollapseBoxSetItems = false
        };

    private static void AddMovie(JellyfinDbContext context, Guid id, Guid folder)
    {
        var name = id.ToString("N");
        context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = MovieType,
            Name = name,
            CleanName = name,
            SortName = name,
            PresentationUniqueKey = name,
            ParentId = folder,
            TopParentId = folder
        });
        context.AncestorIds.Add(new AncestorId { ItemId = id, ParentItemId = folder, Item = null!, ParentItem = null! });
    }
}
