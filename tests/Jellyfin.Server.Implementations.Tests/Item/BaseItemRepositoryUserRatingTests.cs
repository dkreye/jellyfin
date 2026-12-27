using System;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;
using ItemSortBy = Jellyfin.Data.Enums.ItemSortBy;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class BaseItemRepositoryUserRatingTests : SqliteDbTestFixture
{
    private const string MovieType = "MediaBrowser.Controller.Entities.Movies.Movie";

    private readonly BaseItemRepository _repository;
    private readonly User _user = new("test", "auth-provider", "reset-provider");
    private readonly Guid _low = Guid.NewGuid();
    private readonly Guid _high = Guid.NewGuid();
    private readonly Guid _unrated = Guid.NewGuid();

    public BaseItemRepositoryUserRatingTests()
    {
        using (var context = CreateDbContext())
        {
            context.Users.Add(_user);
            AddMovie(context, _low, "A", 4);
            AddMovie(context, _high, "B", 9.5);
            AddMovie(context, _unrated, "C", null);
            context.SaveChanges();
        }

        _repository = CreateBaseItemRepository(new ItemTypeLookup());
    }

    [Fact]
    public void UserRating_SortsDescendingWithUnratedLast()
    {
        var query = Query();
        query.OrderBy = [(ItemSortBy.UserRating, SortOrder.Descending)];

        Assert.Equal([_high, _low, _unrated], _repository.GetItemList(query).Select(i => i.Id));
    }

    [Theory]
    [InlineData(5d, null, "B")]
    [InlineData(null, 5d, "A")]
    [InlineData(4d, 9.5, "AB")]
    public void UserRating_FiltersInclusively(double? min, double? max, string expected)
    {
        var query = Query();
        query.MinUserRating = min;
        query.MaxUserRating = max;

        Assert.Equal(expected, string.Concat(_repository.GetItemList(query).Select(i => i.Name).Order()));
    }

    private InternalItemsQuery Query() => new(_user) { IncludeItemTypes = [BaseItemKind.Movie] };

    private void AddMovie(JellyfinDbContext context, Guid id, string name, double? rating)
    {
        context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = MovieType,
            Name = name,
            CleanName = name,
            SortName = name,
            PresentationUniqueKey = id.ToString("N")
        });

        if (rating is not null)
        {
            context.UserData.Add(new UserData
            {
                ItemId = id,
                Item = null!,
                UserId = _user.Id,
                User = null!,
                CustomDataKey = id.ToString("N"),
                Rating = rating
            });
        }
    }
}
