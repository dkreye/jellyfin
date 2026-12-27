using System;
using System.Collections.Generic;
using System.Linq;
using MediaBrowser.Model.Entities;

namespace Emby.Server.Implementations.Library;

/// <summary>
/// Finds the stream of one episode that corresponds to a stream selected in another one, whose index says nothing here.
/// </summary>
public static class TrackSelectionMatcher
{
    /// <summary>
    /// Finds the audio stream of the same language, preferably with the same title and format.
    /// </summary>
    /// <param name="streams">The streams to search.</param>
    /// <param name="selected">The stream selected in another episode.</param>
    /// <returns>The index of the stream, or null if there is none of that language.</returns>
    public static int? FindAudio(IEnumerable<MediaStream> streams, MediaStream selected)
        => streams
            .Where(i => i.Type == MediaStreamType.Audio && IsSameLanguage(i, selected))
            .OrderByDescending(i => IsSameTitle(i, selected))
            .ThenByDescending(i => i.Channels == selected.Channels)
            .ThenByDescending(i => string.Equals(i.Codec, selected.Codec, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(i => i.IsDefault)
            .ThenBy(i => i.Index)
            .FirstOrDefault()?.Index;

    /// <summary>
    /// Finds the subtitle stream of the same language and kind (full or forced), preferably with the same title and format.
    /// </summary>
    /// <param name="streams">The streams to search.</param>
    /// <param name="selected">The stream selected in another episode.</param>
    /// <returns>The index of the stream, or null if there is none of that language and kind.</returns>
    public static int? FindSubtitle(IEnumerable<MediaStream> streams, MediaStream selected)
        => streams
            .Where(i => i.Type == MediaStreamType.Subtitle && i.IsForced == selected.IsForced && IsSameLanguage(i, selected))
            .OrderByDescending(i => i.IsHearingImpaired == selected.IsHearingImpaired)
            .ThenByDescending(i => IsSameTitle(i, selected))
            .ThenByDescending(i => i.IsExternal == selected.IsExternal)
            .ThenByDescending(i => string.Equals(i.Codec, selected.Codec, StringComparison.OrdinalIgnoreCase))
            .ThenBy(i => i.Index)
            .FirstOrDefault()?.Index;

    private static bool IsSameTitle(MediaStream a, MediaStream b)
        => string.Equals(a.Title ?? string.Empty, b.Title ?? string.Empty, StringComparison.OrdinalIgnoreCase);

    private static bool IsSameLanguage(MediaStream a, MediaStream b)
        => string.Equals(GetLanguage(a), GetLanguage(b), StringComparison.OrdinalIgnoreCase);

    private static string GetLanguage(MediaStream stream)
        => string.IsNullOrEmpty(stream.Language) ? "und" : stream.Language;
}
