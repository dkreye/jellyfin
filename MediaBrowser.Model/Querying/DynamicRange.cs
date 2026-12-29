namespace MediaBrowser.Model.Querying;

/// <summary>
/// The dynamic range of a video to filter by. A video with Dolby Vision and HDR10+ has both.
/// </summary>
public enum DynamicRange
{
    /// <summary>
    /// Standard dynamic range.
    /// </summary>
    SDR,

    /// <summary>
    /// HDR10 without HDR10+ or Dolby Vision.
    /// </summary>
    HDR10,

    /// <summary>
    /// HDR10+, also in addition to Dolby Vision.
    /// </summary>
    HDR10Plus,

    /// <summary>
    /// Hybrid log-gamma without Dolby Vision.
    /// </summary>
    HLG,

    /// <summary>
    /// Dolby Vision of any profile.
    /// </summary>
    DolbyVision
}
