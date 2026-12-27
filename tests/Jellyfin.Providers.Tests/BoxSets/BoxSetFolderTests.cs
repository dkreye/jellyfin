using System;
using System.IO;
using System.Xml;
using MediaBrowser.Providers.BoxSets;
using Xunit;

namespace Jellyfin.Providers.Tests.BoxSets;

public sealed class BoxSetFolderTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("boxsetfolder").FullName;

    public void Dispose() => Directory.Delete(_root, true);

    [Theory]
    [InlineData("Alien", "Alien")]
    [InlineData("alien", "Alien")]
    [InlineData("Star Wars - Episode", "Star Wars: - Episode?")]
    [InlineData("AC DC", "AC/DC")]
    public void Find_GoesByName(string folder, string name)
    {
        var path = Directory.CreateDirectory(Path.Combine(_root, folder)).FullName;
        Directory.CreateDirectory(Path.Combine(_root, folder + " 2"));

        Assert.Equal(path, BoxSetFolder.Find(_root, name));
    }

    [Fact]
    public void Find_WithoutFolder_ReturnsNull()
    {
        Assert.Null(BoxSetFolder.Find(_root, "Alien"));
        Assert.Null(BoxSetFolder.Find(null, "Alien"));
        Assert.Null(BoxSetFolder.Find(Path.Combine(_root, "missing"), "Alien"));
        Assert.Null(BoxSetFolder.FindPoster(null));
        Assert.Equal((null, null), BoxSetFolder.ReadNfo(_root));
    }

    [Fact]
    public void FindPoster_IgnoresOtherFiles()
    {
        File.WriteAllText(Path.Combine(_root, "fanart.jpg"), string.Empty);
        Assert.Null(BoxSetFolder.FindPoster(_root));

        File.WriteAllText(Path.Combine(_root, "Poster.JPG"), string.Empty);
        Assert.Equal(Path.Combine(_root, "Poster.JPG"), BoxSetFolder.FindPoster(_root));
    }

    [Fact]
    public void FindBackground_PrefersBackground()
    {
        Assert.Null(BoxSetFolder.FindBackground(null));
        File.WriteAllText(Path.Combine(_root, "poster.jpg"), string.Empty);
        Assert.Null(BoxSetFolder.FindBackground(_root));

        File.WriteAllText(Path.Combine(_root, "fanart.jpg"), string.Empty);
        Assert.Equal(Path.Combine(_root, "fanart.jpg"), BoxSetFolder.FindBackground(_root));

        File.WriteAllText(Path.Combine(_root, "background.png"), string.Empty);
        Assert.Equal(Path.Combine(_root, "background.png"), BoxSetFolder.FindBackground(_root));
    }

    [Fact]
    public void ReadNfo_ReadsSortTitleAndPlot()
    {
        File.WriteAllText(
            Path.Combine(_root, "collection.nfo"),
            "<!--added-->\n<collection><title>Alien</title><sorttitle> Alien 0 </sorttitle><plot><![CDATA[A & B]]></plot></collection>");

        Assert.Equal(("Alien 0", "A & B"), BoxSetFolder.ReadNfo(_root));
    }

    [Fact]
    public void ReadNfo_Invalid_Throws()
    {
        File.WriteAllText(Path.Combine(_root, "collection.nfo"), "<collection>");

        Assert.Throws<XmlException>(() => BoxSetFolder.ReadNfo(_root));
    }
}
