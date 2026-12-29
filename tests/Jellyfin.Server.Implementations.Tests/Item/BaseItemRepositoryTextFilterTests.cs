using System;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Extensions;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryTextFilterTests : SqliteDbTestFixture
{
    private readonly BaseItemRepository _repository;

    public BaseItemRepositoryTextFilterTests()
    {
        using (var context = CreateDbContext())
        {
            foreach (var (name, type, value) in new[]
            {
                ("A", ItemValueType.Tags, "Überwachung"), ("B", ItemValueType.Tags, "Film Noir"), ("C", ItemValueType.Studios, "Studio Noir"), ("D", ItemValueType.Studios, "Warner Bros. Pictures")
            })
            {
                var item = new BaseItemEntity
                {
                    Id = Guid.NewGuid(),
                    Type = "MediaBrowser.Controller.Entities.Movies.Movie",
                    Name = name,
                    CleanName = name,
                    SortName = name,
                    PresentationUniqueKey = name,
                    Overview = name == "A" ? "Ein Mord auf der INSEL. Übrig bleibt niemand." : name == "B" ? "Die Insel" : null
                };
                var itemValue = new ItemValue { ItemValueId = Guid.NewGuid(), Type = type, Value = value, CleanValue = value.GetCleanValue() };
                context.BaseItems.Add(item);
                context.ItemValues.Add(itemValue);
                context.ItemValuesMap.Add(new ItemValueMap { ItemId = item.Id, Item = item, ItemValueId = itemValue.ItemValueId, ItemValue = itemValue });
            }

            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Theory]
    [InlineData("insel", "AB")]
    [InlineData("insel  mord", "A")]
    [InlineData("übrig", "A")]
    [InlineData("mord fehlt", "")]
    [InlineData("%", "")]
    [InlineData(" ", "ABCD")]
    public void Overview_HasAllWords(string text, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], OverviewContains = text };

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    [Theory]
    [InlineData(null, "ABCD")]
    [InlineData(true, "CD")]
    [InlineData(false, "AB")]
    public void HasStudio_FindsItemsWithAndWithout(bool? hasStudio, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], HasStudio = hasStudio };

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    [Theory]
    [InlineData("uberw", null, "A")]
    [InlineData("NOIR", null, "B")]
    [InlineData(null, "noir", "C")]
    [InlineData(null, "Bros. pic", "D")]
    [InlineData(null, "%", "")]
    [InlineData(" ", " ", "ABCD")]
    [InlineData("noir", "noir", "")]
    public void TagAndStudio_AreFoundByAPart(string? tag, string? studio, string expected)
    {
        var query = new InternalItemsQuery { IncludeItemTypes = [BaseItemKind.Movie], TagContains = tag, StudioContains = studio };

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }
}
