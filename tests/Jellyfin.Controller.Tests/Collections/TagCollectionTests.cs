using System;
using MediaBrowser.Controller.Collections;
using Xunit;

namespace Jellyfin.Controller.Tests.Collections;

public class TagCollectionTests
{
    [Theory]
    [InlineData("topic-Hunde", "Hunde")]
    [InlineData("Topic- Science-Fiction ", "Science-Fiction")]
    [InlineData("fav-Dietmar", "Favoriten von Dietmar")]
    public void TryGetName_CollectionTag_ReturnsTheName(string tag, string expected)
    {
        Assert.True(TagCollection.TryGetName(tag, out var name));
        Assert.Equal(expected, name);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Hunde")]
    [InlineData("topic")]
    [InlineData("fav-")]
    [InlineData("my topic-Hunde")]
    public void TryGetName_OtherTag_ReturnsFalse(string? tag)
        => Assert.False(TagCollection.TryGetName(tag, out _));

    [Fact]
    public void GetSortPrefix_PutsFavoritesFirstThenTopics()
    {
        var favorites = TagCollection.GetSortPrefix("/data/collections/fav-Zoe" + TagCollection.PathSuffix) + "zoe";
        var topic = TagCollection.GetSortPrefix("/data/collections/topic-Affen" + TagCollection.PathSuffix) + "affen";
        var other = TagCollection.GetSortPrefix("/data/collections/fav-007 [boxset]") + "!007";

        Assert.True(string.CompareOrdinal(favorites, topic) < 0);
        Assert.True(string.CompareOrdinal(topic, other) < 0);
        Assert.Equal("!007", other);
    }

    [Fact]
    public void RemoveStale_KeepsOtherTagsAndThoseOfTheNfo()
        => Assert.Equal(
            ["dog", "fav-Dietmar"],
            TagCollection.RemoveStale(["dog", "topic-Hunde", "fav-Dietmar"], ["FAV-dietmar"]));
}
