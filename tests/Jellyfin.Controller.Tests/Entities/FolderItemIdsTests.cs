using System;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Querying;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

[Collection("LibraryManagerTests")]
public class FolderItemIdsTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void GetItems_WithItemIds_KeepsTheFolderAsParentWhenRecursive(bool recursive)
    {
        var folder = new CollectionFolder { Id = Guid.NewGuid() };

        Assert.Equal(recursive ? folder.Id : Guid.Empty, GetQueriedParentId(folder, recursive));
    }

    [Fact]
    public void GetItems_WithItemIdsAtTheUserRoot_SearchesAllLibraries()
        => Assert.Equal(Guid.Empty, GetQueriedParentId(new UserRootFolder { Id = Guid.NewGuid() }, true));

    private static Guid GetQueriedParentId(Folder folder, bool recursive)
    {
        Guid? parentId = null;
        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(i => i.GetItemsResult(It.IsAny<InternalItemsQuery>()))
            .Callback((InternalItemsQuery q) => parentId = q.ParentId)
            .Returns(new QueryResult<BaseItem>([]));

        var previous = BaseItem.LibraryManager;
        BaseItem.LibraryManager = libraryManager.Object;
        try
        {
            // As ItemsController does, which drops the parent it was asked for
            folder.GetItems(new InternalItemsQuery { ItemIds = [Guid.NewGuid()], Recursive = recursive, Parent = null });
        }
        finally
        {
            BaseItem.LibraryManager = previous;
        }

        Assert.NotNull(parentId);
        return parentId.Value;
    }
}
