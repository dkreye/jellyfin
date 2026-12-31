using System;
using System.Linq;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

public class BoxSetDateTests
{
    [Theory]
    [InlineData("1989-07-01 1989,1989-05-01 1989", "1989-05-01 1989")]
    [InlineData("1990-01-02 1990,- 1989", "- 1989")]
    [InlineData("- 1990,1990-03-01 1990", "- 1990")]
    [InlineData("- -,2001-02-03 -", "2001-02-03 2001")]
    [InlineData("- -", "2026-05-01 2026")]
    [InlineData("", "2026-05-01 2026")]
    [InlineData("2026-05-01 2026", "2026-05-01 2026")]
    public void UpdateDate_TakesThatOfTheEarliestItem(string items, string expected)
    {
        var boxSet = new BoxSet();
        Set(boxSet, "2026-05-01 2026");

        var isChanged = boxSet.UpdateDate(items.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(i => Set(new Movie(), i)).ToList());

        var (date, year) = Parse(expected);
        Assert.Equal(date, boxSet.PremiereDate);
        Assert.Equal(year, boxSet.ProductionYear);
        Assert.Equal(!string.Equals(expected, "2026-05-01 2026", StringComparison.Ordinal), isChanged);
    }

    private static BaseItem Set(BaseItem item, string value)
    {
        (item.PremiereDate, item.ProductionYear) = Parse(value);
        return item;
    }

    private static (DateTime? Date, int? Year) Parse(string value)
    {
        var parts = value.Split(' ');
        return (
            parts[0] == "-" ? null : DateTime.ParseExact(parts[0], "yyyy-MM-dd", null),
            parts[1] == "-" ? null : int.Parse(parts[1], null));
    }
}
