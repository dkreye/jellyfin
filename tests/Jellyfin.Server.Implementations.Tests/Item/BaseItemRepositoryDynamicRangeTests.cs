using System;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Model.Querying;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryDynamicRangeTests : SqliteDbTestFixture
{
    private const string Pq = "smpte2084";

    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryDynamicRangeTests()
    {
        using (var context = CreateDbContext())
        {
            Add(context, "sdr", "bt709");
            Add(context, "untagged", null);
            Add(context, "hdr10", Pq);
            Add(context, "hdr10+", Pq, isHdr10Plus: true);
            Add(context, "hlg", "arib-std-b67");
            Add(context, "dv5", null, profile: 5, compatibility: 0);
            Add(context, "dv8", Pq, profile: 8, compatibility: 1);
            Add(context, "dv8+", Pq, isHdr10Plus: true, profile: 8, compatibility: 1);
            var versions = Add(context, "versions", "bt709");
            Add(context, "other version", Pq, primaryId: versions);
            Add(context, "no video", null, isVideo: false);
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData("sdr, untagged, versions", DynamicRange.SDR)]
    [InlineData("hdr10, versions", DynamicRange.HDR10)]
    [InlineData("dv8+, hdr10+", DynamicRange.HDR10Plus)]
    [InlineData("hlg", DynamicRange.HLG)]
    [InlineData("dv5, dv8, dv8+", DynamicRange.DolbyVision)]
    [InlineData("dv8+, hdr10+, hlg", DynamicRange.HLG, DynamicRange.HDR10Plus)]
    public void DynamicRanges_AnyVersion(string expected, params DynamicRange[] ranges)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], DynamicRanges = ranges };

        Assert.Equal(expected, string.Join(", ", _repository.GetItemList(query).Select(i => i.Name).Order(StringComparer.Ordinal)));
    }

    private static Guid Add(JellyfinDbContext context, string name, string? transfer, bool isHdr10Plus = false, int? profile = null, int? compatibility = null, Guid? primaryId = null, bool isVideo = true)
    {
        var item = new BaseItemEntity
        {
            Id = Guid.NewGuid(),
            Type = "MediaBrowser.Controller.Entities.Movies.Movie",
            Name = name,
            CleanName = name,
            SortName = name,
            PrimaryVersionId = primaryId,
            PresentationUniqueKey = name
        };
        context.BaseItems.Add(item);
        context.MediaStreamInfos.Add(new MediaStreamInfo
        {
            ItemId = item.Id,
            Item = item,
            StreamIndex = 0,
            StreamType = isVideo ? MediaStreamTypeEntity.Video : MediaStreamTypeEntity.Audio,
            ColorTransfer = transfer,
            Hdr10PlusPresentFlag = isHdr10Plus ? true : null,
            DvProfile = profile,
            DvBlSignalCompatibilityId = compatibility,
            RpuPresentFlag = profile is null ? null : 1,
            BlPresentFlag = profile is null ? null : 1
        });
        return item.Id;
    }
}
