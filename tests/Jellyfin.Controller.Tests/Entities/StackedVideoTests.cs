using System;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Entities;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

[Collection("LibraryManagerTests")]
public sealed class StackedVideoTests : IDisposable
{
    private readonly ILibraryManager? _previousLibraryManager = BaseItem.LibraryManager;

    private readonly Episode _episode = new()
    {
        Id = Guid.NewGuid(),
        Path = "/S01E01 - pt1.mkv",
        RunTimeTicks = 10,
        AdditionalParts = ["/S01E01 - pt2.mkv", "/S01E01 - pt3.mkv"]
    };

    private readonly Video _part2;
    private readonly Video _part3;

    public StackedVideoTests()
    {
        _part2 = new Video { Id = Guid.NewGuid(), SortName = "pt2", RunTimeTicks = 20, OwnerId = _episode.Id };
        _part3 = new Video { Id = Guid.NewGuid(), SortName = "pt3", RunTimeTicks = 30, OwnerId = _episode.Id };

        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(i => i.GetNewItemId(_episode.AdditionalParts[0], typeof(Video))).Returns(_part2.Id);
        libraryManager.Setup(i => i.GetNewItemId(_episode.AdditionalParts[1], typeof(Video))).Returns(_part3.Id);
        libraryManager.Setup(i => i.GetItemById(_episode.Id)).Returns(_episode);
        libraryManager.Setup(i => i.GetItemById<Video>(_part2.Id)).Returns(_part2);
        libraryManager.Setup(i => i.GetItemById<Video>(_part3.Id)).Returns(_part3);
        BaseItem.LibraryManager = libraryManager.Object;
    }

    public void Dispose()
    {
        BaseItem.LibraryManager = _previousLibraryManager!;
    }

    [Fact]
    public void GetRunTimeTicksForPlayState_Stacked_IsThatOfAllParts()
    {
        Assert.Equal(60, _episode.GetRunTimeTicksForPlayState());
        Assert.Equal(20, _part2.GetRunTimeTicksForPlayState());

        _episode.AdditionalParts = [];
        Assert.Equal(10, _episode.GetRunTimeTicksForPlayState());
    }

    [Fact]
    public void GetStackedVideo_AdditionalPart_StartsAfterThePartsBefore()
    {
        AssertStartsAt(10, _part2);
        AssertStartsAt(30, _part3);
    }

    [Fact]
    public void GetStackedVideo_OtherVideo_IsNull()
    {
        Assert.Null(_episode.GetStackedVideo());
        Assert.Null(new Video { Id = Guid.NewGuid(), OwnerId = _episode.Id }.GetStackedVideo());
        Assert.Null(new Video { Id = _part2.Id, OwnerId = _episode.Id, ExtraType = ExtraType.Trailer }.GetStackedVideo());
    }

    private void AssertStartsAt(long expected, Video part)
    {
        var stacked = part.GetStackedVideo();
        Assert.NotNull(stacked);
        Assert.Same(_episode, stacked.Value.Video);
        Assert.Equal(expected, stacked.Value.StartTicks);
    }
}
