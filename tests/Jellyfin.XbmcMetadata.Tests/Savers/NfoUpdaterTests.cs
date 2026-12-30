using System;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using MediaBrowser.Controller.Collections;
using MediaBrowser.XbmcMetadata.Savers;
using Xunit;

namespace Jellyfin.XbmcMetadata.Tests.Savers;

public class NfoUpdaterTests
{
    private const string Nfo = """
        <?xml version="1.0" encoding="utf-8" standalone="yes"?>
        <!-- von Hand -->
        <movie>
            <title>Falsch</title>
            <plot>Alt</plot>
            <!-- meine Sammlungen -->
            <set><name>Favoriten</name></set>
            <tag>alt</tag>
            <edition>Kinofassung</edition>
            <userrating>9</userrating>
            <eigenes a="1">bleibt</eigenes>
            <genre>Drama</genre>
            <genre>Krimi</genre>
            <uniqueid type="tmdb" default="true">1</uniqueid>
            <uniqueid type="trakt">7</uniqueid>
            <imdbid>tt1</imdbid>
            <thumb aspect="poster">https://example.org/falsch.jpg</thumb>
            <actor>
                <name>Anna</name>
                <role>Eva</role>
                <thumb>anna.jpg</thumb>
            </actor>
        </movie>
        """;

    [Fact]
    public void Edit_OnlyChangedEntries()
    {
        var previous = Parse("<title>Falsch</title><plot>Alt</plot><tagline>online</tagline><genre>Drama</genre><genre>Krimi</genre><lockdata>false</lockdata>");
        var current = Parse("<title>Richtig</title><plot>Alt</plot><tagline>online</tagline><genre>Drama</genre><genre>Thriller</genre><lockdata>false</lockdata>");

        var expected = Nfo
            .Replace("<title>Falsch</title>", "<title>Richtig</title>", StringComparison.Ordinal)
            .Replace("<genre>Krimi</genre>", "<genre>Thriller</genre>", StringComparison.Ordinal);
        Assert.Equal(expected, NfoUpdater.Update(Nfo, previous, current));
    }

    [Theory]
    [InlineData("<movie>\n  <title>Eigener</title>\n  <tmdbid>1</tmdbid>\n</movie>\n", "<movie>\n  <title>Eigener</title>\n  <tmdbid>1</tmdbid>\n  <theporndbid>scenes/7</theporndbid>\n</movie>\n")]
    [InlineData("<movie>\n  <title>Eigener</title>\n</movie>\n", "<movie>\n  <title>Eigener</title>\n  <tmdbid>2</tmdbid>\n  <theporndbid>scenes/7</theporndbid>\n</movie>\n")]
    [InlineData("<movie><name>Film</name><id TMDB=\"1\"/><uniqueid type=\"theporndb\">scenes/6</uniqueid></movie>", "<movie><name>Film</name><id TMDB=\"1\"/><uniqueid type=\"theporndb\">scenes/6</uniqueid></movie>")]
    public void AddMissing_Ids_KeepsTheRest(string nfo, string expected)
        => Assert.Equal(expected, NfoUpdater.AddMissing(nfo, Parse("<title>Online</title><tmdbid>2</tmdbid><theporndbid>scenes/7</theporndbid><tmdbcolid>3</tmdbcolid>")));

    [Theory]
    [InlineData("<plot/>", "<plot>Neu</plot>", "<plot>Neu</plot>")]
    [InlineData("<plot>Alt</plot>", "<plot>Neu</plot><tagline>Neu</tagline>", "<plot>Alt</plot><tagline>Neu</tagline>")]
    [InlineData("<actor><name>A</name></actor>", "<actor><name>A</name><role>R</role></actor><actor><name>B</name></actor>", "<actor><name>A</name></actor>")]
    [InlineData("<plot>Alt</plot>", "<actor><name>A</name><role>R</role></actor>", "<plot>Alt</plot><actor><name>A</name><role>R</role></actor>")]
    [InlineData("<tag>a</tag><tag>b</tag><!--1--><mpaa>12</mpaa>", "<tag>B</tag><tag>c</tag>", "<tag>a</tag><tag>b</tag><!--1--><tag>c</tag><mpaa>12</mpaa>")]
    [InlineData("<country>USA / Kanada</country>", "<country>Kanada</country><country>USA</country>", "<country>USA / Kanada</country>")]
    [InlineData("<ratings><rating name=\"imdb\"><value>5</value></rating></ratings>", "<rating>7</rating><criticrating>80</criticrating>", "<ratings><rating name=\"imdb\"><value>5</value></rating></ratings><criticrating>80</criticrating>")]
    [InlineData("<aired>2001-01-01</aired>", "<premiered>2001-01-01</premiered><releasedate>2001-01-01</releasedate><lockdata>false</lockdata><outline>x</outline><art/>", "<aired>2001-01-01</aired>")]
    public void AddMissing_OnlyWhatTheNfoDoesNotHave(string nfo, string current, string expected)
        => Assert.Equal("<movie>" + expected + "</movie>", NfoUpdater.AddMissing("<movie>" + nfo + "</movie>", Parse(current)));

    [Fact]
    public void AddSet_FollowsTheOthers()
    {
        const string Set = "<set><name>Favoriten</name></set>";
        var result = NfoUpdater.AddSet(Nfo, "movie", GetSet("Studio"), [GetSet("Online")]);

        var expected = Nfo.ReplaceLineEndings("\n").Replace(Set, Set + "\n    <set>\n        <name>Studio</name>\n    </set>", StringComparison.Ordinal);
        Assert.Equal(expected, result.ReplaceLineEndings("\n"));
    }

    [Theory]
    [InlineData("<movie><set>Studio</set></movie>")]
    [InlineData("<movie>\n  <set tmdbcolid=\"5\"><name> Studio </name><overview/></set>\n</movie>\n")]
    [InlineData("<movie><set><name>Andere</name><name>Studio</name></set></movie>")]
    public void AddSet_AlreadyNamed_SameContent(string nfo)
        => Assert.Equal(nfo, NfoUpdater.AddSet(nfo, "movie", GetSet("Studio"), [GetSet("Online")]));

    [Fact]
    public void AddSet_First_KeepsTheOnlineCollection()
    {
        var result = NfoUpdater.AddSet("<movie><title>Film</title><set/></movie>", "movie", GetSet("Studio"), [GetSet("Online"), GetSet("Studio")]);

        Assert.Equal("<movie><title>Film</title><set/><set><name>Online</name></set><set><name>Studio</name></set></movie>", result);
    }

    [Theory]
    [InlineData("<movie><set><name>Falsch</name></set><set><name>Favoriten</name></set></movie>", "<movie><set><name>Favoriten</name></set><set><name>Studio</name></set></movie>")]
    [InlineData("<movie><set tmdbcolid=\"5\">Anders</set></movie>", "<movie><set><name>Studio</name></set></movie>")]
    [InlineData("<movie><set tmdbcolid=\"7\"><name>Studio</name></set><set><name>STUDIO</name></set></movie>", "<movie><set tmdbcolid=\"7\"><name>Studio</name></set></movie>")]
    [InlineData("<movie>\n  <title>Film</title>\n</movie>\n", "<movie>\n  <title>Film</title>\n  <set>\n    <name>Studio</name>\n  </set>\n</movie>\n")]
    [InlineData("<movie><set><name>Falsch</name><name>Andere</name></set><set/><set>Studio</set></movie>", "<movie><set><name>Falsch</name><name>Andere</name></set><set/><set>Studio</set></movie>")]
    public void ReplaceSet_OnlyThatOfTheFormerMatch(string nfo, string expected)
        => Assert.Equal(expected, NfoUpdater.ReplaceSet(nfo, "movie", new OnlineCollection("falsch", "5"), GetSet("Studio")));

    private static XElement GetSet(string name) => new("set", new XElement("name", name));

    [Fact]
    public void Edit_KeepsLineBreaks()
    {
        var nfo = Nfo.ReplaceLineEndings("\r\n");
        var result = NfoUpdater.Update(nfo, Parse("<title>Falsch</title>"), Parse("<title>Richtig</title>"));

        Assert.Equal(nfo.Replace("<title>Falsch</title>", "<title>Richtig</title>", StringComparison.Ordinal), result);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Edit_Plot_EverythingElseIsTheSame(string lineBreak)
    {
        var nfo = """
            <?xml version='1.0' encoding="UTF-8"?>
            <movie>
              <title >Tom &amp; &quot;Jerry&quot;&#160;> 1</title >
              <plot><![CDATA[🎬 Director's Cut (1999)

            Er & <sie>.]]></plot><!--added-->
              <!-- a hoc --><tagline/><set/>
              <eigenes a='1'  b = "2" />
            TAB<tag>flag-NoGerman</tag><!--added--><tag><![CDATA[x]]></tag>

              <fileinfo>
                <streamdetails><video/></streamdetails>
              </fileinfo>
              <userrating>8</userrating>
            </movie>

            """.Replace("TAB", "\t", StringComparison.Ordinal).ReplaceLineEndings(lineBreak);
        var previous = new XElement("movie", new XElement("plot", "🎬 Director's Cut (1999)\n\nEr & <sie>."));
        var current = new XElement("movie", new XElement("plot", "🎬 Director's Cut (1999)\n\nEr & <er>."));

        Assert.Equal(nfo.Replace("Er & <sie>.", "Er & <er>.", StringComparison.Ordinal), NfoUpdater.Update(nfo, previous, current));
        Assert.Equal(
            nfo.Replace("  <userrating>", "  <tmdbid>5</tmdbid>" + lineBreak + "  <userrating>", StringComparison.Ordinal),
            NfoUpdater.AddMissing(nfo, Parse("<tmdbid>5</tmdbid>")));
    }

    [Theory]
    [InlineData("a,b", "a,b,c", "<tag>a</tag><!--1-->\n  <tag>b</tag> <!--2-->\n  <tag>c</tag>\n  ")]
    [InlineData("a,b", "a", "<tag>a</tag><!--1-->\n  ")]
    [InlineData("a,b", "b", "<tag>b</tag> <!--2-->\n  ")]
    [InlineData("a,b", "c", "<tag>c</tag><!--1-->\n  ")]
    [InlineData("a,b", "", "")]
    public void Edit_CommentsStayWithTheirEntry(string before, string after, string expected)
    {
        const string Tags = "<tag>a</tag><!--1-->\n  <tag>b</tag> <!--2-->\n  ";
        const string Around = "<movie>\n  <title>Film</title><!--0-->\n  {0}<!-- Sammlungen -->\n  <set>S</set><!--3-->\n  <userrating>8</userrating>\n</movie>\n";

        Assert.Equal(
            Around.Replace("{0}", expected, StringComparison.Ordinal),
            NfoUpdater.Update(Around.Replace("{0}", Tags, StringComparison.Ordinal), ParseTags(before), ParseTags(after)));

        static XElement ParseTags(string tags)
            => new("movie", tags.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(i => new XElement("tag", i)));
    }

    [Fact]
    public void Edit_NothingChanged_SameContent()
    {
        const string Unusual = "<movie><title a='1'>Film</title><plot/></movie>";
        var content = Parse("<title>Film</title>");

        Assert.Equal(Unusual, NfoUpdater.Update(Unusual, content, content));
    }

    [Fact]
    public void Edit_NewAndClearedEntries()
    {
        const string Before = "<movie>\n  <title>Film</title>\n  <tagline>weg</tagline>\n</movie>\n";
        var result = NfoUpdater.Update(Before, Parse("<tagline>weg</tagline>"), Parse("<tagline></tagline><studio>A24</studio>"));

        Assert.Equal("<movie>\n  <title>Film</title>\n  <studio>A24</studio>\n</movie>\n", result);
    }

    [Fact]
    public void Edit_Actors_KeepsOthersAsTheyAre()
    {
        // An edit loses the sort order
        var previous = Parse("<actor><name>Anna</name><role>Eva</role><type>Actor</type><sortorder>0</sortorder></actor>");
        var current = Parse("<actor><name>Anna</name><role>Eva</role><type>Actor</type></actor>");
        Assert.Equal(Nfo, NfoUpdater.Update(Nfo, previous, current));

        current.Add(XElement.Parse("<actor><name>Bernd</name><role>Adam</role><type>Actor</type></actor>"));
        var result = NfoUpdater.Update(Nfo, previous, current);

        Assert.Contains("<thumb>anna.jpg</thumb>", result, StringComparison.Ordinal);
        Assert.Contains("\n    <actor>\n        <name>Bernd</name>\n        <role>Adam</role>\n        <type>Actor</type>\n    </actor>\n</movie>", result.ReplaceLineEndings("\n"), StringComparison.Ordinal);
    }

    [Fact]
    public void Edit_Ids_KeepTheirForm()
    {
        var result = Root(NfoUpdater.Update(Nfo, Parse("<tmdbid>1</tmdbid><imdbid>tt1</imdbid>"), Parse("<tmdbid>2</tmdbid><tvdbid>5</tvdbid>")));

        Assert.Equal("2", result.Element("uniqueid")!.Value);
        Assert.Equal("true", result.Element("uniqueid")!.Attribute("default")!.Value);
        Assert.Null(result.Element("tmdbid"));
        Assert.Null(result.Element("imdbid"));
        Assert.Equal("5", result.Element("tvdbid")!.Value);
    }

    [Fact]
    public void Edit_Rating_FollowsTheListOfRatings()
    {
        const string Before = "<movie><rating>5</rating><ratings><rating name=\"imdb\"><value>5</value></rating><rating name=\"tomatometerallcritics\"><value>80</value></rating></ratings></movie>";

        Assert.Equal(
            "<movie><ratings><rating name=\"imdb\"><value>5</value></rating><rating name=\"tomatometerallcritics\"><value>80</value></rating></ratings><rating>8</rating></movie>",
            NfoUpdater.Update(Before, Parse("<rating>5</rating>"), Parse("<rating>8</rating>")));
        Assert.Equal(
            "<movie><ratings><rating name=\"tomatometerallcritics\"><value>80</value></rating></ratings></movie>",
            NfoUpdater.Update(Before, Parse("<rating>5</rating>"), Parse(string.Empty)));
    }

    [Fact]
    public void Identified_ReplacesTheTitleAndKeepsTheRest()
    {
        var current = Parse("<title>Richtig</title><plot>Neu</plot><year>2001</year><tag>neu</tag><genre>Komödie</genre><set><name>Online</name></set><userrating>1</userrating><dateadded>2020-01-01 00:00:00</dateadded><imdbid>tt2</imdbid><tmdbid>2</tmdbid>");

        var nfo = NfoUpdater.Update(Nfo, null, current);
        var result = Root(nfo);

        Assert.Equal("Richtig", Assert.Single(result.Elements("title")).Value);
        Assert.Equal("Neu", Assert.Single(result.Elements("plot")).Value);
        Assert.Equal("2001", Assert.Single(result.Elements("year")).Value);
        Assert.Equal("neu", Assert.Single(result.Elements("tag")).Value);
        Assert.Equal("Komödie", Assert.Single(result.Elements("genre")).Value);
        Assert.Equal("tt2", Assert.Single(result.Elements("imdbid")).Value);
        Assert.Equal("2", Assert.Single(result.Elements("uniqueid")).Value);
        Assert.Empty(result.Elements("tmdbid"));
        Assert.Empty(result.Elements("thumb"));
        Assert.Empty(result.Elements("actor"));
        Assert.Empty(result.Elements("dateadded"));

        Assert.Equal("Favoriten", Assert.Single(result.Elements("set")).Value);
        Assert.Equal("Kinofassung", Assert.Single(result.Elements("edition")).Value);
        Assert.Equal("9", Assert.Single(result.Elements("userrating")).Value);
        Assert.Contains("<eigenes a=\"1\">bleibt</eigenes>", nfo, StringComparison.Ordinal);
        Assert.Contains("<!-- von Hand -->", nfo, StringComparison.Ordinal);
        Assert.Contains("<!-- meine Sammlungen -->", nfo, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<movie>\n  <title>Alt</title>\n</movie>\nhttps://www.themoviedb.org/movie/1", "<movie>\n  <title>Neu</title>\n  <tmdbid>2</tmdbid>\n</movie>")]
    [InlineData("https://www.themoviedb.org/movie/1", "<movie>\n  <title>Neu</title>\n  <tmdbid>2</tmdbid>\n</movie>")]
    [InlineData("<movie/>", "<movie>\n  <title>Neu</title>\n  <tmdbid>2</tmdbid>\n</movie>")]
    [InlineData("<movie><id IMDB=\"tt1\" TMDB=\"1\">x</id></movie>", "<movie><id TMDB=\"2\">x</id><title>Neu</title></movie>")]
    public void Identified_OldIdsAreGone(string before, string expected)
        => Assert.Equal(expected, NfoUpdater.Update(before, null, Parse("<title>Neu</title><tmdbid>2</tmdbid>")));

    [Fact]
    public void RemoveMatch_KeepsWhatIsNotOfTheMatch()
    {
        // One genre and the actor are those of the match, the plot was written by hand. Title and collections always stay
        var match = Parse("<title>Falsch</title><plot>Online</plot><genre>Krimi</genre><tag>online</tag><actor><name>Anna</name><role>Eva</role><type>Actor</type><sortorder>0</sortorder></actor><set><name>Favoriten</name></set>");

        var nfo = NfoUpdater.RemoveMatch(Nfo + "\nhttps://www.themoviedb.org/movie/1\n", match, "movie", true);
        var result = Root(nfo);

        Assert.Equal("Falsch", Assert.Single(result.Elements("title")).Value);
        Assert.Equal("Alt", Assert.Single(result.Elements("plot")).Value);
        Assert.Equal("Drama", Assert.Single(result.Elements("genre")).Value);
        Assert.Equal("alt", Assert.Single(result.Elements("tag")).Value);
        Assert.Empty(result.Elements("actor"));
        Assert.Empty(result.Elements("uniqueid"));
        Assert.Empty(result.Elements("imdbid"));
        Assert.Empty(result.Elements("thumb"));
        Assert.Equal("Favoriten", Assert.Single(result.Elements("set")).Value);
        Assert.Equal("Kinofassung", Assert.Single(result.Elements("edition")).Value);
        Assert.Equal("9", Assert.Single(result.Elements("userrating")).Value);
        Assert.Equal("bleibt", Assert.Single(result.Elements("eigenes")).Value);
        Assert.Equal("true", Assert.Single(result.Elements("nomatch")).Value);
        Assert.Contains("<!-- meine Sammlungen -->", nfo, StringComparison.Ordinal);
        Assert.DoesNotContain("themoviedb", nfo, StringComparison.Ordinal);
    }

    [Fact]
    public void RemoveMatch_MatchUnknown_OnlyIds()
        => Assert.Equal(
            "<episodedetails>\n  <title>Folge</title>\n</episodedetails>",
            NfoUpdater.RemoveMatch("<episodedetails>\n  <title>Folge</title>\n  <uniqueid type=\"tvdb\">5</uniqueid>\n</episodedetails>", null, "episodedetails", false));

    [Fact]
    public void IdsOfPlugins_AreRemoved()
    {
        const string Before = "<movie>\n  <title>Alt</title>\n  <theporndbid>5</theporndbid>\n  <eigeneid>7</eigeneid>\n</movie>";

        Assert.Equal(
            "<movie>\n  <title>Alt</title>\n  <eigeneid>7</eigeneid>\n</movie>",
            NfoUpdater.RemoveMatch(Before, null, "movie", false, ["ThePornDB"]));
        Assert.Equal(
            "<movie>\n  <title>Neu</title>\n  <eigeneid>7</eigeneid>\n</movie>",
            NfoUpdater.Update(Before, null, Parse("<title>Neu</title>"), ["ThePornDB"]));
    }

    [Theory]
    [InlineData("true")]
    [InlineData("false")]
    public void Identified_IsNoLongerUnmatched(string value)
        => Assert.Equal(
            "<movie>\n  <title>Neu</title>\n  <nomatch>false</nomatch>\n</movie>",
            NfoUpdater.Update($"<movie>\n  <title>Alt</title>\n  <nomatch>{value}</nomatch>\n</movie>", null, Parse("<title>Neu</title>")));

    [Fact]
    public void Unmatched_ChangesTheEntryOfANewFile()
        => Assert.Equal(
            "<movie>\n  <nomatch>true</nomatch>\n  <title>Alt</title>\n</movie>",
            NfoUpdater.RemoveMatch("<movie>\n  <nomatch>false</nomatch>\n  <title>Alt</title>\n</movie>", null, "movie", true));

    [Theory]
    [InlineData("<plot>Neu</plot>", "")]
    [InlineData("<title>Neu</title>", "title")]
    [InlineData("", "title")]
    [InlineData("<title>Alt</title><rating>7</rating>", "rating")]
    [InlineData("<title>Alt</title><tmdbid>5</tmdbid>", "tmdbid")]
    [InlineData("<title>Alt</title><genre>Drama</genre><outline>Neu</outline>", "")]
    public void GetContradictions_OnlyEntriesOfTheNfoAndIds(string current, string expected)
        => Assert.Equal(
            expected,
            string.Join(',', NfoUpdater.GetContradictions(
                "<movie><title>Alt</title><genre/><ratings><rating name=\"imdb\"><value>5</value></rating></ratings></movie>",
                Parse("<title>Alt</title>"),
                Parse(current.Contains("plot", StringComparison.Ordinal) ? "<title>Alt</title>" + current : current))));

    [Fact]
    public void SeveralEpisodes_AreRejected()
        => Assert.Throws<XmlException>(() => NfoUpdater.Update(
            "<episodedetails><title>1</title></episodedetails>\n<episodedetails><title>2</title></episodedetails>",
            null,
            XElement.Parse("<episodedetails><title>Neu</title></episodedetails>")));

    private static XElement Parse(string content) => XElement.Parse("<movie>" + content + "</movie>");

    private static XElement Root(string nfo) => XDocument.Parse(nfo).Root!;
}
