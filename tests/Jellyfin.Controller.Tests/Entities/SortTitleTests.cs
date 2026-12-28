using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Configuration;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

public class SortTitleTests
{
    [Theory]
    // Translated or without an original title: articles of the metadata language, here German
    [InlineData("Der Pate", "The Godfather", "en", "Pate")]
    [InlineData("Ein Herz und eine Krone", "Roman Holiday", "en", "Herz und eine Krone")]
    [InlineData("An einem Tag wie jeder andere", "The Desperate Hours", "en", "An einem Tag wie jeder andere")]
    [InlineData("Der letzte Urlaub", null, null, "letzte Urlaub")]
    [InlineData("Krieg der Welten", "War of the Worlds", "en", "Krieg der Welten")]
    [InlineData("Dersu Uzala", "Дерсу Узала", "ru", "Dersu Uzala")]
    // Not translated: articles of the original language
    [InlineData("Die Hard", "Die Hard", "en", "Die Hard")]
    [InlineData("La La Land", "La La Land", "en", "La La Land")]
    [InlineData("The Game", "The Game", "en", "Game")]
    [InlineData("La strada", "La strada", "it", "strada")]
    [InlineData("L'avventura", "L'avventura", "it", "avventura")]
    [InlineData("L’Atalante", "L’Atalante", "fr", "Atalante")]
    [InlineData("El Topo", "El Topo", "es", "Topo")]
    [InlineData("Das Boot", "Das Boot", "de", "Boot")]
    [InlineData("A tanú", "A tanú", "hu", "tanú")]
    [InlineData("La Fin", "La Fin", "xx", "La Fin")]
    public void Fill_LeavesOutTheLeadingArticle(string title, string? originalTitle, string? originalLanguage, string expected)
    {
        var movie = new Movie { Name = title, OriginalTitle = originalTitle, OriginalLanguage = originalLanguage, PreferredMetadataLanguage = "de" };

        SortTitle.Fill(movie, new ServerConfiguration());

        Assert.Equal(expected, movie.ForcedSortName);
        Assert.False(SortTitle.IsOwn(movie, new ServerConfiguration()));
    }

    [Fact]
    public void Fill_KeepsAnOwnSortTitle()
    {
        var movie = new Movie { Name = "Der Pate", ForcedSortName = "Pate 1", PreferredMetadataLanguage = "de" };

        SortTitle.Fill(movie, new ServerConfiguration());

        Assert.Equal("Pate 1", movie.ForcedSortName);
        Assert.True(SortTitle.IsOwn(movie, new ServerConfiguration()));
    }
}
