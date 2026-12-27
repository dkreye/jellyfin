using System.Linq;
using System.Text.Json;
using MediaBrowser.Model.Dto;
using MediaBrowser.Providers.Plugins.MdbList;
using Xunit;

namespace Jellyfin.Providers.Tests.MdbList;

public class MdbListRatingsTaskTests
{
    [Fact]
    public void ParseRatings_ScalesKnownSourcesToTen()
    {
        using var json = JsonDocument.Parse(
            """
            {"ratings":[
              {"source":"imdb","value":7.7,"votes":1234},
              {"source":"tomatoes","value":87,"votes":200},
              {"source":"popcorn","value":91,"votes":null},
              {"source":"letterboxd","value":4.1},
              {"source":"metacritic","value":null},
              {"source":"trakt","value":0},
              {"source":"unknown","value":5}
            ]}
            """);

        var ratings = MdbListRatingsTask.ParseRatings(json.RootElement);

        Assert.Equal(
            [("imdb", 7.7, 1234), ("rottenTomatoesCritic", 8.7, 200), ("rottenTomatoesAudience", 9.1, null)],
            ratings.Select(r => (r.Source, r.Value, r.Votes)));
    }

    [Fact]
    public void Merge_KeepsOneRatingPerSource()
    {
        var merged = ItemRating.Merge(
            [new ItemRating { Source = "nfo", Value = 9 }],
            [new ItemRating { Source = "nfo", Value = 5 }, new ItemRating { Source = "imdb", Value = 7 }]);

        Assert.Equal([("nfo", 9d), ("imdb", 7d)], merged!.Select(r => (r.Source, r.Value)));
        Assert.Null(ItemRating.Merge(null, []));
    }
}
