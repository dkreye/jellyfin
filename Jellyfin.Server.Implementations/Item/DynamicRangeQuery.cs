#pragma warning disable RS0030 // Do not use banned APIs

using System;
using System.Linq;
using System.Linq.Expressions;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Server.Implementations.Extensions;
using MediaBrowser.Model.Querying;

namespace Jellyfin.Server.Implementations.Item;

/// <summary>
/// Finds the video streams with a dynamic range the way MediaStream.GetVideoColorRange tells it.
/// </summary>
public static class DynamicRangeQuery
{
    private static readonly string[] _dolbyVisionTags = ["dovi", "dvh1", "dvhe", "dav1"];

    private static readonly int?[] _dolbyVisionProfiles = [5, 7, 8, 10];

    private static readonly int?[] _dolbyVisionBaseLayers = [0, 1, 2, 4, 6];

    private static Expression<Func<MediaStreamInfo, bool>> IsPq => s => s.ColorTransfer == "smpte2084";

    private static Expression<Func<MediaStreamInfo, bool>> IsHlg => s => s.ColorTransfer == "arib-std-b67";

    private static Expression<Func<MediaStreamInfo, bool>> IsHdr10Plus => s => s.Hdr10PlusPresentFlag == true;

    private static Expression<Func<MediaStreamInfo, bool>> IsDolbyVision
        => s => _dolbyVisionProfiles.Contains(s.DvProfile)
            && ((s.RpuPresentFlag == 1 && s.BlPresentFlag == 1 && _dolbyVisionBaseLayers.Contains(s.DvBlSignalCompatibilityId))
                || (s.CodecTag != null && _dolbyVisionTags.Contains(s.CodecTag)));

    /// <summary>
    /// Creates a filter for the video streams with a dynamic range.
    /// </summary>
    /// <param name="range">The dynamic range.</param>
    /// <returns>The filter.</returns>
    public static Expression<Func<MediaStreamInfo, bool>> Is(DynamicRange range)
    {
        Expression<Func<MediaStreamInfo, bool>> isVideo = s => s.StreamType == MediaStreamTypeEntity.Video;
        return isVideo.And(range switch
        {
            DynamicRange.DolbyVision => IsDolbyVision,
            DynamicRange.HDR10Plus => IsPq.And(IsHdr10Plus),
            DynamicRange.HDR10 => IsPq.And(IsHdr10Plus.Or(IsDolbyVision).Not()),
            DynamicRange.HLG => IsHlg.And(IsDolbyVision.Not()),
            _ => IsPq.Or(IsHlg).Or(IsDolbyVision).Not()
        });
    }
}
