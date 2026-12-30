using System.Collections.Generic;
using Emby.Naming.Common;
using Emby.Naming.Video;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Providers.Manager;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.Manager;

public class CertainMatchTests
{
    [Theory]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "Atemlos vor Angst", "Sorcerer", 1977, true)]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "Atemlos vor Angst", "Anders", 1977, true)]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "Anders", "Sorcerer", 1978, true)]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "Anders", "Sorcerer", 1979, false)]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "Sorcerer", "Sorcerer", null, false)]
    [InlineData("Sorcerer (1977)", "Atemlos vor Angst (1977)", "The Sorcerer's Apprentice", null, 1977, false)]
    [InlineData("Sorcerer", "Atemlos vor Angst", "Sorcerer", null, 1977, false)]
    [InlineData("Buddy Buddy (1981)", "Buddy Buddy (1981) - 528p", "Buddy Buddy", null, 1981, true)]
    [InlineData("WALL-E (2008)", "WALL-E (2008)", "WALL·E", null, 2008, true)]
    [InlineData("Alien - Covenant (2017)", "Alien - Covenant (2017)", "Alien: Covenant", null, 2017, true)]
    [InlineData("Le fabuleux destin d'Amelie Poulain (2001)", "Die fabelhafte Welt der Amelie (2001)", "Die fabelhafte Welt der Amélie", null, 2001, true)]
    [InlineData("Der weisse Hai (1975)", "Jaws (1975)", "Der weiße Hai", null, 1975, true)]
    [InlineData("8 (2009)", "8 (2009)", "8½", null, 2009, false)]
    public void Movie_NeedsTitleAndYear(string folder, string file, string title, string? originalTitle, int? year, bool expected)
    {
        var match = Create(new MovieInfo { Name = folder, Path = $"/media/{folder}/{file}.mkv" });

        Assert.Equal(expected, match.Find([new Result(title, originalTitle, year)], i => [i.Title, i.OriginalTitle], i => i.Year) is not null);
    }

    [Fact]
    public void Movie_PrefersTheExactYear()
    {
        var match = Create(new MovieInfo { Name = "Mulan (2020)", Path = "/media/Mulan (2020)/Mulan (2020).mkv" });
        var results = new List<Result> { new("Mulan", null, 1998), new("Mulan", null, 2021), new("Mulan", null, 2020) };

        Assert.Same(results[2], match.Find(results, i => [i.Title], i => i.Year));
    }

    [Theory]
    [InlineData("Falk", 1, true)]
    [InlineData("Falk", 2, false)]
    [InlineData("Falk (2018)", 2, true)]
    [InlineData("Falk (2010)", 1, false)]
    public void Series_WithoutYear_NeedsTheOnlyTitle(string folder, int count, bool expected)
    {
        var match = Create(new SeriesInfo { Name = folder, Path = "/media/" + folder });
        var results = new List<Result> { new("Falk", null, 2018), new("Falk", null, 1990) };

        Assert.Equal(expected, match.Find(results[..count], i => [i.Title], i => i.Year) is not null);
    }

    [Fact]
    public void TitleOfFormerMatch_DoesNotCount()
    {
        var results = new List<Result> { new("Titel 2", null, 2022), new("Titel", null, 2010) };

        // Several movies in one folder
        var movie = Create(new MovieInfo { Name = "Titel 2", Year = 2022, Path = "/media/Titel (2022).mkv" });
        Assert.Equal(["Titel"], movie.Names);
        Assert.Null(movie.Find(results, i => [i.Title], i => i.Year));

        var series = Create(new SeriesInfo { Name = "Titel 2", Year = 2022, Path = "/media/Titel (2010)" });
        Assert.Equal(["Titel"], series.Names);
        Assert.Same(results[1], series.Find(results, i => [i.Title], i => i.Year));
    }

    [Fact]
    public void Names_AreFolderAndFile()
    {
        Assert.Equal(["Sorcerer", "Atemlos vor Angst"], Create(new MovieInfo { Name = "Sorcerer (1977)", Path = "/media/Sorcerer (1977)/Atemlos vor Angst (1977).mkv" }).Names);
        Assert.Equal(["Mr. X"], Create(new MovieInfo { Name = "Mr. X (2000)", Path = "/media/Mr. X (2000)" }).Names);
        Assert.Empty(Create(new MovieInfo()).Names);
    }

    private static CertainMatch Create(ItemLookupInfo info)
    {
        var namingOptions = new NamingOptions();
        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(i => i.ParseName(It.IsAny<string>())).Returns((string name) =>
        {
            var result = VideoResolver.CleanDateTime(name, namingOptions);
            return new ItemLookupInfo
            {
                Name = VideoResolver.TryCleanString(result.Name, namingOptions, out var newName) ? newName : result.Name,
                Year = result.Year
            };
        });

        return new CertainMatch(info, libraryManager.Object);
    }

    private sealed record Result(string Title, string? OriginalTitle, int? Year);
}
