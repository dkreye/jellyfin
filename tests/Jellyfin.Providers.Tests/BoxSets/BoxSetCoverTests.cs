using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MediaBrowser.Controller.Drawing;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Entities;
using MediaBrowser.Providers.BoxSets;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.BoxSets;

public sealed class BoxSetCoverTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("boxsetcover").FullName;
    private readonly string _folder;
    private readonly Mock<IImageProcessor> _imageProcessor = new();
    private readonly List<ImageCollageOptions> _collages = [];

    public BoxSetCoverTests()
    {
        _folder = Path.Combine(_root, "metadata");
        _imageProcessor.Setup(i => i.SupportsImageCollageCreation).Returns(true);
        _imageProcessor.Setup(i => i.CreateImageCollage(It.IsAny<ImageCollageOptions>(), It.IsAny<string?>()))
            .Callback((ImageCollageOptions options, string? _) =>
            {
                _collages.Add(options);
                File.WriteAllText(options.OutputPath, "collage");
            });
    }

    public void Dispose() => Directory.Delete(_root, true);

    [Fact]
    public void Update_WithoutCover_CreatesACollageOfDifferentTitles()
    {
        var item = new BoxSet { Name = "Collection" };

        Assert.True(Update(item, Movie("d", 2017), Movie("a", 1982, "1", "Final Cut"), Movie("b", 1982, "1"), Movie("c", 2000)));

        // 1982 once, without the edition, then 2000 and 2017
        Assert.Equal(["b", "d", "c", "b"], Assert.Single(_collages).InputPaths.Select(Path.GetFileNameWithoutExtension));
        Assert.True(BoxSetCover.IsGenerated(item.GetImageInfo(ImageType.Primary, 0), _folder));
        Assert.True(File.Exists(item.GetImagePath(ImageType.Primary, 0)));
    }

    [Fact]
    public void Update_OnlyRendersAgainWhenThePostersChange()
    {
        var item = new BoxSet { Name = "Collection" };
        var first = Movie("a", 1982);
        var second = Movie("b", 2017);

        Assert.True(Update(item, first, second));
        var firstCover = item.GetImagePath(ImageType.Primary, 0);
        Assert.False(Update(item, first, second));
        Assert.Single(_collages);

        Assert.True(Update(item, first, second, Movie("c", 2020)));
        BoxSetCover.DeleteUnused(item, _folder);

        Assert.Equal(2, _collages.Count);
        Assert.False(File.Exists(firstCover));
        Assert.Equal([item.GetImagePath(ImageType.Primary, 0)], Directory.GetFiles(_folder));
    }

    [Fact]
    public void Update_WithARealCover_LeavesItAlone()
    {
        var item = new BoxSet { Name = "Collection" };
        var cover = CreateFile("poster");
        item.SetImage(new ItemImageInfo { Path = cover, Type = ImageType.Primary }, 0);

        Assert.False(Update(item, Movie("a", 1982), Movie("b", 2017)));
        Assert.Equal(cover, item.GetImagePath(ImageType.Primary, 0));
    }

    [Fact]
    public void Update_WithASingleTitle_UsesItsPoster()
    {
        var item = new BoxSet { Name = "Collection" };

        Assert.True(Update(item, Movie("a", 1982, "1", "Final Cut"), Movie("b", 1982, "1")));

        Assert.Empty(_collages);
        Assert.Equal("b", File.ReadAllText(item.GetImagePath(ImageType.Primary, 0)));
    }

    [Fact]
    public void CopyOwn_LeavesTheOriginalOutOfReach()
    {
        var item = new BoxSet { Name = "Collection" };
        var poster = CreateFile("poster");

        var copy = BoxSetCover.CopyOwn(poster, _folder);
        Assert.NotNull(copy);
        Assert.True(BoxSetCover.Set(item, copy));
        Assert.False(BoxSetCover.Set(item, BoxSetCover.CopyOwn(poster, _folder)!));
        Assert.True(BoxSetCover.IsOwn(item.GetImageInfo(ImageType.Primary, 0), _folder));
        Assert.False(Update(item, Movie("a", 1982)));

        // The poster is gone, so the collage takes over
        item.RemoveImage(item.GetImageInfo(ImageType.Primary, 0));
        Assert.True(Update(item, Movie("a", 1982)));
        BoxSetCover.DeleteUnused(item, _folder);

        Assert.False(File.Exists(copy));
        Assert.True(File.Exists(poster));
    }

    [Fact]
    public void SetBackground_ReplacesTheOthersAndSurvivesTheCleanup()
    {
        var item = new BoxSet { Name = "Collection" };
        item.AddImage(new ItemImageInfo { Path = CreateFile("downloaded1"), Type = ImageType.Backdrop });
        item.AddImage(new ItemImageInfo { Path = CreateFile("downloaded2"), Type = ImageType.Backdrop });
        var background = CreateFile("background");

        var copy = BoxSetCover.CopyOwn(background, _folder);
        Assert.NotNull(copy);
        Assert.True(BoxSetCover.SetBackground(item, copy));
        Assert.False(BoxSetCover.SetBackground(item, copy));
        Assert.True(Update(item, Movie("a", 1982)));
        BoxSetCover.DeleteUnused(item, _folder);

        Assert.Equal([copy], item.GetImages(ImageType.Backdrop).Select(i => i.Path));
        Assert.True(BoxSetCover.IsOwn(item.GetImageInfo(ImageType.Backdrop, 0), _folder));
        Assert.True(File.Exists(copy));
        Assert.True(File.Exists(item.GetImagePath(ImageType.Primary, 0)));
        Assert.True(File.Exists(background));
    }

    [Fact]
    public void UpdateLandscape_WithoutBackground_CreatesACollage()
    {
        var item = new BoxSet { Name = "Collection" };
        var children = new[] { Movie("a", 1982), Movie("b", 2000) };

        Assert.True(UpdateLandscape(item, children));
        Assert.False(UpdateLandscape(item, children));
        Assert.True(Update(item, children));
        BoxSetCover.DeleteUnused(item, _folder);

        Assert.Equal((3, 1280, 720), (_collages[0].Columns, _collages[0].Width, _collages[0].Height));
        Assert.Equal(["a", "b"], _collages[0].InputPaths.Select(Path.GetFileNameWithoutExtension));
        Assert.True(BoxSetCover.IsGenerated(item.GetImageInfo(ImageType.Thumb, 0), _folder));
        Assert.True(File.Exists(item.GetImagePath(ImageType.Thumb, 0)));
        Assert.True(File.Exists(item.GetImagePath(ImageType.Primary, 0)));
    }

    [Fact]
    public void UpdateLandscape_GivesWayToABackground()
    {
        var item = new BoxSet { Name = "Collection" };
        var children = new[] { Movie("a", 1982), Movie("b", 2000) };
        Assert.True(UpdateLandscape(item, children));

        item.AddImage(new ItemImageInfo { Path = CreateFile("background"), Type = ImageType.Backdrop });

        Assert.True(UpdateLandscape(item, children));
        Assert.False(item.HasImage(ImageType.Thumb));
        Assert.False(UpdateLandscape(item, children));
    }

    [Fact]
    public void UpdateLandscape_WithARealImage_LeavesItAlone()
    {
        var item = new BoxSet { Name = "Collection" };
        var thumb = CreateFile("thumb");
        item.SetImage(new ItemImageInfo { Path = thumb, Type = ImageType.Thumb }, 0);

        Assert.False(UpdateLandscape(item, Movie("a", 1982), Movie("b", 2000)));
        Assert.Equal(thumb, item.GetImagePath(ImageType.Thumb, 0));
    }

    [Fact]
    public void UpdateLandscape_WithASingleTitle_UsesItsBackground()
    {
        var item = new BoxSet { Name = "Collection" };
        var movie = Movie("a", 1982);
        Assert.False(UpdateLandscape(item, movie));

        movie.AddImage(new ItemImageInfo { Path = CreateFile("background"), Type = ImageType.Backdrop });

        Assert.True(UpdateLandscape(item, movie));
        Assert.Empty(_collages);
        Assert.Equal("background", File.ReadAllText(item.GetImagePath(ImageType.Thumb, 0)));
    }

    [Fact]
    public void Update_WithoutPosters_CreatesNothing()
    {
        var item = new BoxSet { Name = "Collection" };

        Assert.False(Update(item, new Movie { Id = Guid.NewGuid(), Name = "a" }));
        Assert.False(item.HasImage(ImageType.Primary));
    }

    [Fact]
    public void UpdateFolder_ReplacesTheFormerCopyOfASingleCover()
    {
        var item = new Folder { Name = "Author" };
        var books = new[] { Book("a"), Book("b"), Book("c") };
        Directory.CreateDirectory(_folder);
        var copy = Path.Combine(_folder, "poster.jpg");
        File.Copy(books[0].GetImagePath(ImageType.Primary, 0), copy);
        item.SetImage(new ItemImageInfo { Path = copy, Type = ImageType.Primary }, 0);

        Assert.True(BoxSetCover.UpdateFolder(item, books, _folder, _imageProcessor.Object));

        Assert.False(File.Exists(copy));
        Assert.Equal(["a", "c", "b", "a"], Assert.Single(_collages).InputPaths.Select(Path.GetFileNameWithoutExtension));
        Assert.False(BoxSetCover.UpdateFolder(item, books, _folder, _imageProcessor.Object));
    }

    [Fact]
    public void UpdateFolder_LeavesAnUploadedCoverAlone()
    {
        var item = new Folder { Name = "Author" };
        Directory.CreateDirectory(_folder);
        var uploaded = Path.Combine(_folder, "poster.jpg");
        File.WriteAllText(uploaded, "uploaded");
        item.SetImage(new ItemImageInfo { Path = uploaded, Type = ImageType.Primary }, 0);

        Assert.False(BoxSetCover.UpdateFolder(item, [Book("a"), Book("b")], _folder, _imageProcessor.Object));
        Assert.True(File.Exists(uploaded));
    }

    private Book Book(string name)
    {
        var book = new Book { Id = Guid.NewGuid(), Name = name };
        book.SetImage(new ItemImageInfo { Path = CreateFile(name), Type = ImageType.Primary }, 0);
        return book;
    }

    private bool Update(BoxSet item, params BaseItem[] children)
        => BoxSetCover.Update(item, () => children, _folder, _imageProcessor.Object);

    private bool UpdateLandscape(BoxSet item, params BaseItem[] children)
        => BoxSetCover.UpdateLandscape(item, () => children, _folder, _imageProcessor.Object);

    private Movie Movie(string name, int year, string? tmdbId = null, string? edition = null)
    {
        var movie = new Movie { Id = Guid.NewGuid(), Name = name, ProductionYear = year, Edition = edition };
        if (tmdbId is not null)
        {
            movie.SetProviderId(MetadataProvider.Tmdb, tmdbId);
        }

        movie.SetImage(new ItemImageInfo { Path = CreateFile(name), Type = ImageType.Primary }, 0);
        return movie;
    }

    private string CreateFile(string name)
    {
        var path = Path.Combine(_root, name + ".jpg");
        File.WriteAllText(path, name);
        return path;
    }
}
