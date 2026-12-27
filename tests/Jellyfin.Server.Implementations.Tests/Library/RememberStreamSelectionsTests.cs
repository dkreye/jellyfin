using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AutoFixture;
using AutoFixture.AutoMoq;
using Emby.Server.Implementations.IO;
using Emby.Server.Implementations.Library;
using Jellyfin.Database.Implementations.Entities;
using Jellyfin.Database.Implementations.Enums;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Globalization;
using MediaBrowser.Model.IO;
using Moq;
using Xunit;

namespace Jellyfin.Server.Implementations.Tests.Library;

/// <summary>
/// German audio and subtitles preferred, subtitles only with foreign audio.
/// Every item has German (1) and English (2) audio, German forced (3) and full (4) subtitles.
/// </summary>
public class RememberStreamSelectionsTests
{
    private const string SeriesKey = "series";

    private readonly Dictionary<Guid, UserItemData> _userData = [];
    private readonly Dictionary<Guid, BaseItem> _items = [];
    private readonly Mock<IUserDataManager> _userDataManager = new();
    private readonly MediaSourceManager _mediaSourceManager;
    private readonly User _user = new("test", "auth-provider", "reset-provider")
    {
        AudioLanguagePreference = "ger",
        PlayDefaultAudioTrack = false,
        SubtitleLanguagePreference = "ger",
        SubtitleMode = SubtitlePlaybackMode.Smart,
        RememberAudioSelections = true,
        RememberSubtitleSelections = true
    };

    public RememberStreamSelectionsTests()
    {
        var fixture = new Fixture().Customize(new AutoMoqCustomization());
        fixture.Inject<IFileSystem>(fixture.Create<ManagedFileSystem>());

        _userDataManager.Setup(i => i.GetUserData(It.IsAny<User>(), It.IsAny<BaseItem>()))
            .Returns((User _, BaseItem item) => Copy(_userData[item.Id]));
        _userDataManager.Setup(i => i.GetEpisodesWithStreamSelection(It.IsAny<User>(), SeriesKey, It.IsAny<bool>()))
            .Returns((User _, string _, bool subtitles) => _userData
                .Where(i => (subtitles ? i.Value.SubtitleStreamIndex : i.Value.AudioStreamIndex) is not null)
                .Select(i => i.Key)
                .ToList());
        _userDataManager.Setup(i => i.SaveUserData(It.IsAny<User>(), It.IsAny<BaseItem>(), It.IsAny<UserItemData>(), It.IsAny<UserDataSaveReason>(), It.IsAny<CancellationToken>()))
            .Callback((User user, BaseItem item, UserItemData data, UserDataSaveReason _, CancellationToken _) => Save(item, data));
        fixture.Inject(_userDataManager.Object);

        var libraryManager = new Mock<ILibraryManager>();
        libraryManager.Setup(i => i.GetItemById(It.IsAny<Guid>())).Returns((Guid id) => _items[id]);
        fixture.Inject(libraryManager.Object);

        var localization = new Mock<ILocalizationManager>();
        localization.Setup(i => i.FindLanguageInfo(It.IsAny<string>()))
            .Returns((string s) => string.IsNullOrEmpty(s) ? null : new CultureDto(s, s, s, [s]));
        fixture.Inject(localization.Object);

        var streams = new Mock<IMediaStreamRepository>();
        streams.Setup(i => i.GetMediaStreams(It.IsAny<MediaStreamQuery>())).Returns(() => Streams());
        fixture.Inject(streams.Object);

        _mediaSourceManager = fixture.Create<MediaSourceManager>();
    }

    [Fact]
    public void AutomaticSelection_IsNotRemembered()
    {
        var movie = Add(new Movie());

        Play(movie, 1, 3);

        Assert.Null(_userData[movie.Id].AudioStreamIndex);
        Assert.Null(_userData[movie.Id].SubtitleStreamIndex);
    }

    [Fact]
    public void ChangedAudio_IsRemembered_AndBringsItsSubtitles()
    {
        var movie = Add(new Movie());

        Play(movie, 2, 4);

        Assert.Equal(2, _userData[movie.Id].AudioStreamIndex);
        Assert.Null(_userData[movie.Id].SubtitleStreamIndex);
        Assert.Equal((2, 4), GetDefaults(movie));
    }

    [Fact]
    public void ChangedBack_IsForgotten()
    {
        var movie = Add(new Movie());

        Play(movie, 2, -1);
        Assert.Equal((2, -1), GetDefaults(movie));

        Play(movie, 1, 3);
        Assert.Equal((1, 3), GetDefaults(movie));
        Assert.Null(_userData[movie.Id].AudioStreamIndex);
        Assert.Null(_userData[movie.Id].SubtitleStreamIndex);
    }

    [Fact]
    public void EpisodeSelection_AppliesToTheSeries_AndTheLastOneWins()
    {
        var first = Add(new Episode { SeriesPresentationUniqueKey = SeriesKey });
        var second = Add(new Episode { SeriesPresentationUniqueKey = SeriesKey });
        var third = Add(new Episode { SeriesPresentationUniqueKey = SeriesKey });

        Play(first, 2, 4);
        Assert.Equal((2, 4), GetDefaults(second));

        // Playing on with it changes nothing, turning the subtitles off does
        Play(second, 2, 4);
        Assert.Null(_userData[second.Id].AudioStreamIndex);
        Play(second, 2, -1);
        Assert.Equal((2, -1), GetDefaults(first));
        Assert.Equal((2, -1), GetDefaults(third));

        // Back to what the server selects by itself: nothing is left of the former selections
        Play(third, 1, 3);
        Assert.Equal((1, 3), GetDefaults(first));
        Assert.All(_userData.Values, i => Assert.Null(i.AudioStreamIndex));
        Assert.All(_userData.Values, i => Assert.Null(i.SubtitleStreamIndex));
    }

    private static List<MediaStream> Streams() =>
    [
        new() { Index = 0, Type = MediaStreamType.Video },
        new() { Index = 1, Type = MediaStreamType.Audio, Language = "ger" },
        new() { Index = 2, Type = MediaStreamType.Audio, Language = "eng", IsDefault = true },
        new() { Index = 3, Type = MediaStreamType.Subtitle, Language = "ger", IsForced = true },
        new() { Index = 4, Type = MediaStreamType.Subtitle, Language = "ger" }
    ];

    private static UserItemData Copy(UserItemData data)
        => new() { Key = data.Key, AudioStreamIndex = data.AudioStreamIndex, SubtitleStreamIndex = data.SubtitleStreamIndex };

    private BaseItem Add(BaseItem item)
    {
        item.Id = Guid.NewGuid();
        item.OriginalLanguage = "eng";
        _items[item.Id] = item;
        _userData[item.Id] = new UserItemData { Key = "key" };
        return item;
    }

    private void Play(BaseItem item, int audio, int subtitle)
    {
        var data = Copy(_userData[item.Id]);
        if (_mediaSourceManager.RememberStreamSelections(item, _user, data, audio, subtitle))
        {
            Save(item, data);
        }
    }

    private void Save(BaseItem item, UserItemData data)
    {
        _userData[item.Id] = Copy(data);
        _userDataManager.Raise(i => i.UserDataSaved += null, new UserDataSaveEventArgs { UserData = data, Item = item });
    }

    private (int? Audio, int? Subtitle) GetDefaults(BaseItem item)
    {
        var source = new MediaSourceInfo { MediaStreams = Streams() };
        _mediaSourceManager.SetDefaultAudioAndSubtitleStreamIndices(item, source, _user);
        return (source.DefaultAudioStreamIndex, source.DefaultSubtitleStreamIndex);
    }
}
