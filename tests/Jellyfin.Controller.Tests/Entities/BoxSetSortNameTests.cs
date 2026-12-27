using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Model.Configuration;
using Moq;
using Xunit;

namespace Jellyfin.Controller.Tests.Entities;

[Collection("LibraryManagerTests")]
public class BoxSetSortNameTests
{
    [Fact]
    public void SortName_PrefersForcedOverDefaultOverName()
    {
        var configurationManager = new Mock<IServerConfigurationManager>();
        configurationManager.Setup(i => i.Configuration).Returns(new ServerConfiguration());
        BaseItem.ConfigurationManager = configurationManager.Object;

        var item = new BoxSet { Name = "Zeta" };
        Assert.Equal("zeta", item.SortName);

        item.DefaultSortName = "Beta";
        Assert.Equal("beta", item.SortName);

        item.ForcedSortName = "Alpha";
        Assert.Equal("alpha", item.SortName);

        item.ForcedSortName = null;
        item.DefaultSortName = null;
        Assert.Equal("zeta", item.SortName);
    }
}
