using Emby.Server.Implementations.Library;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.Library;

public class TrackSelectionMatcherTests
{
    [Fact]
    public void FindAudio_PrefersTheSameTitleWithinTheLanguage()
    {
        MediaStream[] streams = [Audio(1, "ger"), Audio(2, "eng", "Commentary"), Audio(3, "eng")];

        Assert.Equal(3, TrackSelectionMatcher.FindAudio(streams, Audio(7, "eng")));
        Assert.Equal(2, TrackSelectionMatcher.FindAudio(streams, Audio(7, "eng", "Commentary")));
        Assert.Null(TrackSelectionMatcher.FindAudio(streams, Audio(7, "fre")));
    }

    [Fact]
    public void FindSubtitle_KeepsFullAndForcedApart()
    {
        MediaStream[] streams = [Subtitle(3, "ger", true), Subtitle(4, "ger", false)];

        Assert.Equal(4, TrackSelectionMatcher.FindSubtitle(streams, Subtitle(9, "ger", false)));
        Assert.Equal(3, TrackSelectionMatcher.FindSubtitle(streams, Subtitle(9, "ger", true)));
        Assert.Null(TrackSelectionMatcher.FindSubtitle([Subtitle(3, "ger", true)], Subtitle(9, "ger", false)));
    }

    private static MediaStream Audio(int index, string language, string? title = null)
        => new() { Type = MediaStreamType.Audio, Index = index, Language = language, Title = title };

    private static MediaStream Subtitle(int index, string language, bool forced)
        => new() { Type = MediaStreamType.Subtitle, Index = index, Language = language, IsForced = forced };
}
