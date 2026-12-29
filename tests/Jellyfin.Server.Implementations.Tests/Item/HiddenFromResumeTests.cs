using System;
using System.Globalization;
using System.Linq;
using Emby.Server.Implementations.Data;
using Jellyfin.Database.Implementations;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Server.Implementations.Item;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using Xunit;
using BaseItemKind = Jellyfin.Data.Enums.BaseItemKind;

namespace Jellyfin.Server.Implementations.Tests.Item;

public sealed class HiddenFromResumeTests : SqliteDbTestFixture
{
    private const string MovieType = "MediaBrowser.Controller.Entities.Movies.Movie";
    private const string SeriesType = "MediaBrowser.Controller.Entities.TV.Series";
    private const string EpisodeType = "MediaBrowser.Controller.Entities.TV.Episode";

    private static readonly DateTime _played = new(2026, 12, 1, 20, 0, 0, DateTimeKind.Utc);

    private readonly BaseItemRepository _repository;
    private readonly NextUpService _nextUp;
    private readonly User _user = new("test", "auth-provider", "reset-provider");
    private readonly User _otherUser = new("other", "auth-provider", "reset-provider");
    private readonly Guid _library = Guid.NewGuid();
    private readonly Guid _movie = Guid.NewGuid();
    private readonly Guid _version = Guid.NewGuid();
    private readonly Guid _series = Guid.NewGuid();
    private readonly Guid _episode = Guid.NewGuid();

    public HiddenFromResumeTests()
    {
        using (var context = CreateDbContext())
        {
            context.Users.Add(_user);
            context.Users.Add(_otherUser);
            Add(context, _movie, MovieType, "Movie");
            Add(context, _version, MovieType, "Version", primaryId: _movie);
            Add(context, _series, SeriesType, "Series");
            Add(context, _episode, EpisodeType, "Episode", seriesId: _series);
            context.SaveChanges();

            foreach (var user in new[] { _user, _otherUser })
            {
                AddStarted(context, user, _version);
                AddStarted(context, user, _episode);
            }

            context.SaveChanges();
        }

        var itemTypeLookup = new ItemTypeLookup();
        _repository = CreateBaseItemRepository(itemTypeLookup);
        _nextUp = new NextUpService(CreateDbContextFactory(), itemTypeLookup, _repository);
    }

    [Fact]
    public void NothingHidden_ShowsAll()
    {
        Assert.Equal(["Episode", "Version"], Resume(_user));
        Assert.Single(NextUp(_user));
    }

    [Fact]
    public void HiddenMovie_LeavesOutTheStartedVersion()
    {
        Hide(_movie, _played.AddHours(1));

        Assert.Equal(["Episode"], Resume(_user));
        Assert.Single(NextUp(_user));
    }

    [Fact]
    public void HiddenSeries_LeavesOutItsEpisodesAndNextUp()
    {
        Hide(_series, _played.AddHours(1));

        Assert.Equal(["Version"], Resume(_user));
        Assert.Empty(NextUp(_user));
    }

    [Fact]
    public void Hidden_OtherUserAndFilterKeepAll()
    {
        Hide(_movie, _played.AddHours(1));
        Hide(_series, _played.AddHours(1));

        Assert.Equal(["Episode", "Version"], Resume(_otherUser));
        Assert.Single(NextUp(_otherUser));
        Assert.Equal(["Episode", "Version"], Resume(_user, excludeHidden: false));
    }

    [Fact]
    public void PlayedSinceHidden_ComesBack()
    {
        Hide(_movie, _played.AddHours(-1));
        Hide(_series, _played.AddHours(-1));

        Assert.Equal(["Episode", "Version"], Resume(_user));
        Assert.Single(NextUp(_user));
    }

    [Fact]
    public void GetMarkedId_SeriesOfAnEpisodeAndPrimaryVersion()
    {
        var movie = new Movie { Id = _version };
        Assert.Equal(_version, HiddenFromResume.GetMarkedId(movie));

        movie.SetPrimaryVersionId(_movie);
        Assert.Equal(_movie, HiddenFromResume.GetMarkedId(movie));

        Assert.Equal(_series, HiddenFromResume.GetMarkedId(new Episode { Id = _episode, SeriesId = _series }));
        Assert.Equal(_episode, HiddenFromResume.GetMarkedId(new Episode { Id = _episode }));
    }

    private string[] Resume(User user, bool excludeHidden = true)
        => _repository.GetItemList(new InternalItemsQuery(user)
        {
            IncludeItemTypes = [BaseItemKind.Movie, BaseItemKind.Episode],
            IsResumable = true,
            ExcludeHiddenFromResume = excludeHidden,
            IncludeOwnedItems = true
        }).Select(i => i.Name!).Order().ToArray();

    private string[] NextUp(User user)
        => _nextUp.GetNextUpSeriesKeys(new InternalItemsQuery(user) { TopParentIds = [_library] }, DateTime.MinValue).ToArray();

    private void Hide(Guid itemId, DateTime date)
    {
        using var context = CreateDbContext();
        context.CustomItemDisplayPreferences.Add(new CustomItemDisplayPreferences(
            _user.Id,
            itemId,
            HiddenFromResume.Client,
            HiddenFromResume.Key,
            date.Ticks.ToString(CultureInfo.InvariantCulture)));
        context.SaveChanges();
    }

    private void Add(JellyfinDbContext context, Guid id, string type, string name, Guid? primaryId = null, Guid? seriesId = null)
        => context.BaseItems.Add(new BaseItemEntity
        {
            Id = id,
            Type = type,
            Name = name,
            CleanName = name,
            SortName = name,
            TopParentId = _library,
            PrimaryVersionId = primaryId,
            SeriesId = seriesId,
            SeriesPresentationUniqueKey = seriesId?.ToString("N"),
            PresentationUniqueKey = (primaryId ?? id).ToString("N")
        });

    private static void AddStarted(JellyfinDbContext context, User user, Guid itemId)
        => context.UserData.Add(new UserData
        {
            ItemId = itemId,
            Item = null!,
            UserId = user.Id,
            User = null!,
            CustomDataKey = itemId.ToString("N"),
            PlaybackPositionTicks = 1000,
            LastPlayedDate = _played
        });
}
