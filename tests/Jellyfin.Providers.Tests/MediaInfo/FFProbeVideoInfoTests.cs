using System;
using AutoFixture;
using AutoFixture.AutoMoq;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Entities;
using MediaBrowser.Providers.MediaInfo;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.MediaInfo;

public class FFProbeVideoInfoTests
{
    private readonly FFProbeVideoInfo _fFProbeVideoInfo;

    public FFProbeVideoInfoTests()
    {
        var serverConfiguration = new ServerConfiguration()
        {
            DummyChapterDuration = (int)TimeSpan.FromMinutes(5).TotalSeconds
        };
        var serverConfig = new Mock<IServerConfigurationManager>();
        serverConfig.Setup(c => c.Configuration)
            .Returns(serverConfiguration);

        IFixture fixture = new Fixture().Customize(new AutoMoqCustomization { ConfigureMembers = true });
        fixture.Inject(serverConfig);
        _fFProbeVideoInfo = fixture.Create<FFProbeVideoInfo>();
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public void CreateDummyChapters_InvalidRuntime_ThrowsArgumentException(long? runtime)
    {
        Assert.Throws<ArgumentException>(
            () => _fFProbeVideoInfo.CreateDummyChapters(new Video()
            {
                RunTimeTicks = runtime
            }));
    }

    [Theory]
    [InlineData(null, 0)]
    [InlineData(0L, 0)]
    [InlineData(1L, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 3, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 5, 1)]
    [InlineData((TimeSpan.TicksPerMinute * 5) + 1, 1)]
    [InlineData(TimeSpan.TicksPerMinute * 50, 10)]
    public void CreateDummyChapters_ValidRuntime_CorrectChaptersCount(long? runtime, int chaptersCount)
    {
        var chapters = _fFProbeVideoInfo.CreateDummyChapters(new Video()
        {
            RunTimeTicks = runtime
        });

        Assert.Equal(chaptersCount, chapters.Length);
    }

    [Theory]
    [InlineData(1L)]
    [InlineData(TimeSpan.TicksPerMinute * 3)]
    [InlineData(TimeSpan.TicksPerMinute * 5)]
    [InlineData((TimeSpan.TicksPerMinute * 5) + 1)]
    [InlineData((TimeSpan.TicksPerMinute * 50) + 1)]
    public void CreateDummyChapters_PositiveRuntime_NoChapterBeyondRuntime(long runtime)
    {
        var chapters = _fFProbeVideoInfo.CreateDummyChapters(new Video()
        {
            RunTimeTicks = runtime
        });

        Assert.All(chapters, chapter => Assert.True(chapter.StartPositionTicks < runtime));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FetchEmbeddedInfo_NoExtra_AppliesContainerDates(bool replaceAllMetadata)
    {
        var video = new Video();

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(replaceAllMetadata), new LibraryOptions());

        Assert.Equal(2016, video.ProductionYear);
        Assert.Equal(new DateTime(2016, 5, 4, 0, 0, 0, DateTimeKind.Utc), video.PremiereDate);
    }

    [Theory]
    [InlineData(typeof(Movie), false, null)]
    [InlineData(typeof(Movie), true, null)]
    [InlineData(typeof(Episode), false, null)]
    [InlineData(typeof(Episode), true, 7)]
    public void FetchEmbeddedInfo_MovieOrEpisode_TakesOnlyWhatIsSwitchedOn(Type type, bool isSwitchedOn, int? expectedNumber)
    {
        var video = (Video)Activator.CreateInstance(type)!;
        video.Name = "Name";
        video.ProductionYear = 1989;

        _fFProbeVideoInfo.FetchEmbeddedInfo(
            video,
            CreateFullMediaInfo(),
            CreateRefreshOptions(true),
            new LibraryOptions { EnableEmbeddedTitles = isSwitchedOn, EnableEmbeddedEpisodeInfos = isSwitchedOn });

        Assert.Equal(isSwitchedOn ? "Tag" : "Name", video.Name);
        Assert.Equal(expectedNumber, video.IndexNumber);
        Assert.Equal(1989, video.ProductionYear);
        Assert.Null(video.PremiereDate);
        Assert.Null(video.Overview);
        Assert.Null(video.OfficialRating);
        Assert.Null(video.ForcedSortName);
        Assert.Empty(video.Genres);
        Assert.Empty(video.Studios);
    }

    [Theory]
    [InlineData("/v/Test (2006).mkv", 2006, null)]
    [InlineData("/v/Test (2006-07-15).mkv", 2006, "2006-07-15")]
    [InlineData("/v/Test.mkv", 2016, "2016-05-04")]
    public void FetchEmbeddedInfo_HomeVideo_PrefersDateInName(string path, int expectedYear, string? expectedDate)
    {
        // A date of the file from a former scan
        var video = new Video { Name = "Test", Path = path, ProductionYear = 2026, PremiereDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc) };

        video.BeforeMetadataRefresh(true);
        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateFullMediaInfo(), CreateRefreshOptions(true), new LibraryOptions());

        Assert.Equal(expectedYear, video.ProductionYear);
        Assert.Equal(expectedDate, video.PremiereDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void FetchEmbeddedInfo_HomeVideo_IsDescribedByFile()
    {
        var video = new Video { Name = "Name" };

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateFullMediaInfo(), CreateRefreshOptions(false), new LibraryOptions());

        Assert.Equal("Name", video.Name);
        Assert.Equal("Comment", video.Overview);
        Assert.Equal("FSK-12", video.OfficialRating);
        Assert.Equal(["Genre"], video.Genres);
        Assert.Equal(["Studio"], video.Studios);
        Assert.Equal(2016, video.ProductionYear);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FetchEmbeddedInfo_Extra_IgnoresContainerDates(bool replaceAllMetadata)
    {
        var video = new Video
        {
            ExtraType = ExtraType.Trailer,
            ProductionYear = 1982,
            PremiereDate = new DateTime(1982, 6, 25, 0, 0, 0, DateTimeKind.Utc)
        };

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(replaceAllMetadata), new LibraryOptions());

        Assert.Equal(1982, video.ProductionYear);
        Assert.Equal(new DateTime(1982, 6, 25, 0, 0, 0, DateTimeKind.Utc), video.PremiereDate);
    }

    [Fact]
    public void FetchEmbeddedInfo_ExtraWithoutDates_StaysWithoutDates()
    {
        var video = new Video
        {
            ExtraType = ExtraType.Trailer
        };

        _fFProbeVideoInfo.FetchEmbeddedInfo(video, CreateMediaInfoWithDates(), CreateRefreshOptions(false), new LibraryOptions());

        Assert.Null(video.ProductionYear);
        Assert.Null(video.PremiereDate);
    }

    private static MediaBrowser.Model.MediaInfo.MediaInfo CreateFullMediaInfo()
    {
        var info = CreateMediaInfoWithDates();
        info.Name = "Tag";
        info.ForcedSortName = "Sort";
        info.Overview = "Comment";
        info.OfficialRating = "FSK-12";
        info.Genres = ["Genre"];
        info.Studios = ["Studio"];
        info.IndexNumber = 7;
        return info;
    }

    private static MediaBrowser.Model.MediaInfo.MediaInfo CreateMediaInfoWithDates()
        => new()
        {
            ProductionYear = 2016,
            PremiereDate = new DateTime(2016, 5, 4, 0, 0, 0, DateTimeKind.Utc)
        };

    private static MetadataRefreshOptions CreateRefreshOptions(bool replaceAllMetadata)
        => new(Mock.Of<IDirectoryService>())
        {
            ReplaceAllMetadata = replaceAllMetadata
        };
}
