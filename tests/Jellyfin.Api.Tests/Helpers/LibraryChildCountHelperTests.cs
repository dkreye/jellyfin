using System;
using System.Linq;
using Jellyfin.Api.Helpers;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using Moq;
using Xunit;

namespace Jellyfin.Api.Tests.Helpers;

public static class LibraryChildCountHelperTests
{
    [Fact]
    public static void Apply_CollectionsAcrossLibraries_CountsItemsOfTheLibraryOnly()
    {
        var libraryId = Guid.NewGuid();
        var inLibrary = new[] { Guid.NewGuid(), Guid.NewGuid() };
        var elsewhere = Guid.NewGuid();
        var mixed = CreateCollection(inLibrary[0], inLibrary[1], elsewhere);
        var single = CreateCollection(inLibrary[1], elsewhere);
        var empty = CreateCollection();

        var libraryManager = new Mock<ILibraryManager>();
        libraryManager
            .Setup(i => i.GetItemList(It.Is<InternalItemsQuery>(q => q.Recursive && q.ParentId.Equals(libraryId) && q.ItemIds.Length == 3)))
            .Returns(inLibrary.Select(i => new Movie { Id = i }).ToArray<BaseItem>());

        BaseItem[] items = [mixed, single, empty];
        var dtos = items.Select(i => new BaseItemDto { Id = i.Id, ChildCount = 9 }).ToArray();

        LibraryChildCountHelper.Apply(libraryManager.Object, items, dtos, libraryId, null);

        Assert.Equal([2, 1, 9], dtos.Select(i => i.ChildCount!.Value));
    }

    [Fact]
    public static void Apply_CollectionListedWithoutItsLinks_LoadsThem()
    {
        var libraryId = Guid.NewGuid();
        var inLibrary = Guid.NewGuid();
        var stored = CreateCollection(inLibrary, Guid.NewGuid());
        var listed = new BoxSet { Id = stored.Id };

        var libraryManager = new Mock<ILibraryManager>();
        libraryManager
            .Setup(i => i.GetItemList(It.Is<InternalItemsQuery>(q => q.ItemIds.Length == 1 && q.ItemIds[0].Equals(listed.Id))))
            .Returns([stored]);
        libraryManager
            .Setup(i => i.GetItemList(It.Is<InternalItemsQuery>(q => q.ParentId.Equals(libraryId) && q.ItemIds.Length == 2)))
            .Returns([new Movie { Id = inLibrary }]);
        var dto = new BaseItemDto { Id = listed.Id, ChildCount = 9 };

        LibraryChildCountHelper.Apply(libraryManager.Object, [new Movie { Id = Guid.NewGuid() }, listed], [dto], libraryId, null);

        Assert.Equal(1, dto.ChildCount);
    }

    private static BoxSet CreateCollection(params Guid[] childIds)
        => new()
        {
            Id = Guid.NewGuid(),
            LinkedChildren = childIds.Select(i => new LinkedChild { ItemId = i }).ToArray()
        };
}
