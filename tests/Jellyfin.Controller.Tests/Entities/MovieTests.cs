using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.MediaInfo;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

public class MovieTests
{
    [Theory]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000) {edition-Final Cut} - 528p.mkv", false, "Final Cut")]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000).mkv", false, "Final Cut")]
    [InlineData("/m/Film (2000) {edition-Final Cut}/Film (2000).mkv", true, null)]
    [InlineData("/m/Film (2000) {Edition-(Open Matte 4x3)}/a.mkv", false, "(Open Matte 4x3)")]
    [InlineData("/m/Film (2000)/Film (2000).mkv", false, null)]
    public void GetEditionFromPath_Valid(string path, bool isInMixedFolder, string? expected)
    {
        var mediaSourceManager = new Mock<IMediaSourceManager>();
        mediaSourceManager.Setup(x => x.GetPathProtocol(It.IsAny<string>())).Returns(MediaProtocol.File);
        MediaBrowser.Controller.Entities.BaseItem.MediaSourceManager = mediaSourceManager.Object;

        Assert.Equal(expected, new Movie { Path = path, IsInMixedFolder = isInMixedFolder }.GetEditionFromPath());
    }
}
