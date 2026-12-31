using System;
using System.Globalization;
using MediaBrowser.Controller.Entities;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

public class VideoDateTests
{
    [Theory]
    [InlineData("Beach (2006).mkv", 2006, null)]
    [InlineData("Beach (2006-07-15).mkv", 2006, "2006-07-15")]
    [InlineData("Beach (15.07.2006).mkv", 2006, "2006-07-15")]
    [InlineData("Beach (2) (2006-07-15) cut.mkv", 2006, "2006-07-15")]
    [InlineData("Beach.mkv", null, null)]
    [InlineData("IMG_2006.mov", null, null)]
    [InlineData("Beach (2160).mkv", null, null)]
    [InlineData("Beach (2006-13-45).mkv", null, null)]
    public void GetDateInName_OnlyInParentheses(string name, int? expectedYear, string? expectedDate)
    {
        var result = new Video { Path = "/media/" + name }.GetDateInName();

        Assert.Equal(expectedYear, result?.Year);
        Assert.Equal(expectedDate, result?.Date?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Assert.True(result?.Date is null || result.Value.Date.Value.Kind == DateTimeKind.Utc);
    }

    [Fact]
    public void BeforeMetadataRefresh_KnownDate_IsOnlyReplacedOnRequest()
    {
        var video = new Video { Name = "Beach", Path = "/media/Beach (2006-07-15).mkv", ProductionYear = 1999 };

        video.BeforeMetadataRefresh(false);
        Assert.Equal(1999, video.ProductionYear);
        Assert.Null(video.PremiereDate);

        video.BeforeMetadataRefresh(true);
        Assert.Equal(2006, video.ProductionYear);
        Assert.Equal(15, video.PremiereDate?.Day);
    }
}
