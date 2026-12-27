using System.IO;
using System.Linq;
using Emby.Server.Implementations.Library.Resolvers.Books;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Resolvers;
using MediaBrowser.Model.IO;
using Moq;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.Library;

public class BookResolverTests
{
    [Theory]
    [InlineData("a.epub")]
    [InlineData("a.epub", "cover.jpg")]
    [InlineData("a.epub", "b.pdf")]
    public void Directory_StaysADirectory(params string[] files)
        => Assert.Null(Resolve("/books/Author/Title", true, files));

    [Fact]
    public void OnlyBookOfADirectory_OwnsItsCover()
    {
        var book = Assert.IsType<Book>(Resolve("/books/Author/Title/a.epub", false, "a.epub", "cover.jpg", "metadata.opf"));

        Assert.Equal("a", book.Name);
        Assert.False(book.IsInMixedFolder);
    }

    [Fact]
    public void OneOfSeveralBooks_DoesNotOwnTheCover()
        => Assert.True(Assert.IsType<Book>(Resolve("/books/Author/a.epub", false, "a.epub", "b.pdf", "cover.jpg")).IsInMixedFolder);

    private static BaseItem? Resolve(string path, bool isDirectory, params string[] files)
    {
        var directory = isDirectory ? path : Path.GetDirectoryName(path)!;
        var entries = files.Select(i => new FileSystemMetadata { FullName = directory + "/" + i }).ToArray();
        var directoryService = new Mock<IDirectoryService>();
        directoryService.Setup(i => i.GetFiles(directory)).Returns(entries.ToList());

        IItemResolver resolver = new BookResolver(directoryService.Object);
        return resolver.ResolvePath(new ItemResolveArgs(null, Mock.Of<ILibraryManager>())
        {
            CollectionType = CollectionType.books,
            FileInfo = new FileSystemMetadata { FullName = path, IsDirectory = isDirectory },
            FileSystemChildren = isDirectory ? entries : []
        });
    }
}
