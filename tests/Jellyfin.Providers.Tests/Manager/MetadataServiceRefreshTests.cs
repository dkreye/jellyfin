using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Configuration;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.IO;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Configuration;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.IO;
using MediaBrowser.Model.Providers;
using MediaBrowser.Providers.Manager;
using MediaBrowser.Providers.Movies;
using MediaBrowser.Providers.Videos;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Jellyfin.Providers.Tests.Manager
{
    public class MetadataServiceRefreshTests
    {
        [Theory]
        // RemoveOldMetadata is only ever set by an explicit user action - a refresh with "replace all
        // metadata", or Identify. A provider failing must not silently downgrade that to a merge: the
        // providers that did answer supplied the replacement, and the old values are the wrong match
        // the user asked to get rid of.
        [InlineData(false)]
        [InlineData(true)]
        public async Task RefreshWithProviders_ReplaceAllMetadata_ErasesOldDataWhenAProviderAnswers(bool allProvidersSucceed)
        {
            var item = new Movie
            {
                Name = "Test Movie",
                Overview = "existing overview"
            };

            // The provider owning the overview fails, so it contributes nothing to the replacement.
            var failing = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            failing.Setup(p => p.Name).Returns("Failing");
            failing.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .Returns(allProvidersSucceed
                    ? Task.FromResult(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie() })
                    : Task.FromException<MetadataResult<Movie>>(new FormatException("bad id")));

            var succeeding = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            succeeding.Setup(p => p.Name).Returns("Succeeding");
            succeeding.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Name = "Test Movie", Tagline = "new tagline" }
                });

            var service = new TestMetadataService();
            var result = await service.RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true
                },
                [failing.Object, succeeding.Object]).ConfigureAwait(true);

            Assert.Equal(allProvidersSucceed ? 0 : 1, result.Failures);
            Assert.Equal("new tagline", item.Tagline);
            Assert.Null(item.Overview);
        }

        [Fact]
        public async Task RefreshWithProviders_ReplaceAllMetadata_KeepsExistingDataWhenEveryRemoteProviderFails()
        {
            var item = new Movie
            {
                Name = "Test Movie",
                Overview = "existing overview"
            };

            // Something has to contribute for the merge to run at all, otherwise the item is never touched
            // and the case is moot. The local provider is the replacement the remote ones did not deliver.
            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Name = "Test Movie", Tagline = "new tagline" }
                });

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Failing");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .Returns(Task.FromException<MetadataResult<Movie>>(new HttpRequestException("unreachable")));

            var service = new TestMetadataService();
            var result = await service.RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true
                },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(1, result.Failures);
            Assert.Equal("new tagline", item.Tagline);

            // No remote provider answered, so erasing the overview would lose it for good.
            Assert.Equal("existing overview", item.Overview);
        }

        [Theory]
        [InlineData("2026-06-15", "1989-09-01", "1989-09-01")]
        [InlineData("1990-01-05", "1989-09-01", "1989-09-01")]
        [InlineData("2026-06-15", null, "2026-06-15")]
        public async Task RefreshWithProviders_OnlyMissingMetadata_TakesOnlineDate(string stored, string? online, string expected)
        {
            static DateTime Parse(string date) => DateTime.Parse(date, CultureInfo.InvariantCulture);

            var item = new Movie { Name = "Test Movie", PremiereDate = Parse(stored) };

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { ProductionYear = 1989 } });

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { PremiereDate = online is null ? null : Parse(online) } });

            await new TestMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.FullRefresh },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(Parse(expected), item.PremiereDate);
        }

        [Fact]
        public async Task RefreshWithProviders_ReplaceAllMetadata_KeepsWhatTheFileSaysAboutHomeVideo()
        {
            var item = new Video { Name = "Beach", Overview = "file", Genres = ["file"], PremiereDate = new DateTime(2006, 7, 15, 0, 0, 0, DateTimeKind.Utc) };

            var local = new Mock<ILocalMetadataProvider<Video>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Video> { HasMetadata = true, Item = new Video { Overview = "nfo" } });

            await new TestVideoMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Video> { Item = item },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true
                },
                [local.Object]).ConfigureAwait(true);

            Assert.Equal("nfo", item.Overview);
            Assert.Equal(["file"], item.Genres);
            Assert.Equal(2006, item.PremiereDate?.Year);
        }

        [Theory]
        [InlineData(null, null, "Film", 2020)]
        [InlineData("Titel", 1989, "Titel", 1989)]
        public async Task RefreshWithProviders_ReplaceAllMetadata_KeepsTitleAndYearWithoutAnotherSource(string? name, int? year, string expectedName, int expectedYear)
        {
            var item = new Movie { Name = "Film", ProductionYear = 2020 };

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Name = name, ProductionYear = year } });

            await new TestMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true
                },
                [local.Object]).ConfigureAwait(true);

            Assert.Equal(expectedName, item.Name);
            Assert.Equal(expectedYear, item.ProductionYear);
        }

        [Theory]
        [InlineData(MetadataRefreshMode.Default)]
        [InlineData(MetadataRefreshMode.FullRefresh)]
        public async Task RefreshWithProviders_CollectionTagGoneFromNfo_IsRemoved(MetadataRefreshMode mode)
        {
            var item = new Movie { Name = "Test Movie", Tags = ["dog", "topic-Hunde", "fav-Dietmar"] };

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Tags = ["fav-Dietmar", "topic-Katzen"] } });

            await new TestMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = mode },
                [local.Object]).ConfigureAwait(true);

            Assert.Equal(new HashSet<string> { "dog", "fav-Dietmar", "topic-Katzen" }, new HashSet<string>(item.Tags));
        }

        [Theory]
        [InlineData(MetadataRefreshMode.Default, true, new[] { "B", "C" }, new[] { "A" }, new[] { "B", "C" })]
        [InlineData(MetadataRefreshMode.FullRefresh, true, new[] { "B", "C" }, new[] { "A" }, new[] { "B", "C" })]
        [InlineData(MetadataRefreshMode.Default, true, new string[0], new[] { "A", "B" }, new string[0])]
        [InlineData(MetadataRefreshMode.FullRefresh, true, new string[0], new[] { "A", "B" }, new string[0])]
        [InlineData(MetadataRefreshMode.Default, false, new string[0], new string[0], new[] { "A", "B" })]
        public async Task RefreshWithProviders_SetGoneFromNfo_IsNoted(MetadataRefreshMode mode, bool completelyRead, string[] sets, string[] former, string[] remaining)
        {
            var item = new Movie { Name = "Test Movie" };
            item.AddCollectionName("A", "1");
            item.AddCollectionName("B");

            var nfo = new Movie { CollectionTmdbIds = completelyRead ? [] : null };
            foreach (var set in sets)
            {
                nfo.AddCollectionName(set);
            }

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = nfo });

            await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = mode },
                [local.Object]).ConfigureAwait(true);

            Assert.Equal(former, item.FormerCollectionNames);
            Assert.Equal(remaining, item.CollectionNames);
            Assert.Equal(remaining.Length == 0 ? null : remaining[0], item.CollectionName);
        }

        [Fact]
        public async Task RefreshWithProviders_ReplaceAllMetadataWhileSaving_LocalMetadataWins()
        {
            var item = new Movie { Name = "Test Movie", Overview = "old overview" };

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Overview = "nfo overview", Ratings = [new ItemRating { Source = ItemRating.NfoSource, Value = 10 }] }
                });

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Overview = "online overview", Tagline = "online tagline" }
                });

            await new TestMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true
                },
                [local.Object, remote.Object],
                isSavingMetadata: true).ConfigureAwait(true);

            Assert.Equal("nfo overview", item.Overview);
            Assert.Equal("online tagline", item.Tagline);
            Assert.Equal(10, Assert.Single(item.Ratings).Value);
        }

        [Fact]
        public async Task RefreshWithProviders_Identified_KeepsWhatStaysInTheNfo()
        {
            var item = new Movie
            {
                Name = "Wrong",
                Edition = "Director's Cut",
                Tags = ["old"],
                Ratings = [new ItemRating { Source = ItemRating.NfoSource, Value = 9 }]
            };
            item.AddCollectionName("Favorites");

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Name = "Right", Tags = ["new"], CollectionName = "Online" }
                });

            await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true,
                    RemoveOldMetadata = true,
                    SearchResult = new RemoteSearchResult { Name = "Right" }
                },
                [remote.Object]).ConfigureAwait(true);

            Assert.Equal("Right", item.Name);
            Assert.Equal(["new"], item.Tags);
            Assert.Equal("Director's Cut", item.Edition);
            Assert.Equal(["Favorites"], item.CollectionNames);
            Assert.Equal("Favorites", item.CollectionName);
            Assert.Equal(9, Assert.Single(item.Ratings).Value);
        }

        [Theory]
        [InlineData(MetadataRefreshMode.Default, false)]
        [InlineData(MetadataRefreshMode.FullRefresh, false)]
        [InlineData(MetadataRefreshMode.FullRefresh, true)]
        public async Task RefreshWithProviders_FirstMatch_NfoStaysAndOnlineFillsTheRest(MetadataRefreshMode mode, bool replaceAll)
        {
            var item = new Movie { Name = "File name", Tagline = "stored" };
            var online = new Movie { Name = "Online", Overview = "online", Tagline = "online", Genres = ["online"] };
            online.SetProviderId(MetadataProvider.Tmdb, "1");

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Name = "Nfo" }, EmptyEntries = ["plot"] });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = online });

            var result = await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = mode,
                    ReplaceAllMetadata = replaceAll,
                    RemoveOldMetadata = replaceAll
                },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.True(result.IsNewlyMatched);
            Assert.True(result.CanCompleteNfo);
            Assert.Equal("Nfo", item.Name);
            Assert.Null(item.Overview);
            Assert.Equal("online", item.Tagline);
            Assert.Equal(["online"], item.Genres);
            Assert.Equal("1", item.GetProviderId(MetadataProvider.Tmdb));
        }

        [Theory]
        [InlineData(null, true, true)]
        [InlineData(null, false, false)]
        [InlineData("1", true, false)]
        public async Task RefreshWithProviders_IdOnlyFoundOnline_IsNewlyMatched(string? nfoId, bool isFound, bool expected)
        {
            var item = new Movie { Name = "Test Movie" };
            var nfo = new Movie { Name = "NFO" };
            nfo.SetProviderId(MetadataProvider.TmdbCollection, "5");
            if (nfoId is not null)
            {
                nfo.SetProviderId(MetadataProvider.Imdb, "tt000000" + nfoId);
            }

            var online = new Movie { Name = "Online" };
            online.SetProviderId(MetadataProvider.Tmdb, "1");

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = nfo });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = isFound, Item = online });

            var result = await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.FullRefresh },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(expected, result.IsNewlyMatched);
            Assert.True(result.HasLocalMetadata);
            Assert.Equal(isFound, result.CanCompleteNfo);
        }

        [Theory]
        // Ids of the item and the NFO: Tmdb/Imdb
        [InlineData("1/", "/", true, "1/")]
        [InlineData("1/", "2/", true, "1/")]
        [InlineData("1/", "/tt0000001", true, "1/")]
        [InlineData("1/tt0000001", "/tt0000001", false, "/tt0000001")]
        [InlineData("1/tt0000001", "2/tt0000001", false, "2/tt0000001")]
        [InlineData("1/", "1/tt0000001", false, "1/tt0000001")]
        [InlineData("/", "/", false, "/")]
        public async Task RefreshWithProviders_NfoDecidesWhichIdsThereAre(string itemIds, string nfoIds, bool isGone, string expected)
        {
            static Movie Create(string name, string ids)
            {
                var movie = new Movie { Name = name };
                movie.TrySetProviderId(MetadataProvider.Tmdb, ids.Split('/')[0]);
                movie.TrySetProviderId(MetadataProvider.Imdb, ids.Split('/')[1]);
                return movie;
            }

            foreach (var mode in new[] { MetadataRefreshMode.Default, MetadataRefreshMode.FullRefresh })
            {
                var item = Create("Alt", itemIds);
                var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
                local.Setup(p => p.Name).Returns("Local");
                local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = Create("NFO", nfoIds) });
                string? askedIds = null;
                var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
                remote.Setup(p => p.Name).Returns("Remote");
                remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync((MovieInfo info, CancellationToken _) =>
                    {
                        askedIds = info.GetProviderId(MetadataProvider.Tmdb) + "/" + info.GetProviderId(MetadataProvider.Imdb);
                        return new MetadataResult<Movie> { HasMetadata = false };
                    });

                var result = await new TestMovieMetadataService().RefreshWithProvidersInternal(
                    new MetadataResult<Movie> { Item = item },
                    new MovieInfo { Name = item.Name, ProviderIds = item.ProviderIds },
                    new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = mode },
                    [local.Object, remote.Object]).ConfigureAwait(true);

                Assert.Equal(isGone, result.IsMatchGone);
                Assert.Equal(expected, item.GetProviderId(MetadataProvider.Tmdb) + "/" + item.GetProviderId(MetadataProvider.Imdb));
                Assert.Equal(isGone ? null : expected, askedIds);
            }
        }

        [Theory]
        [InlineData(MetadataRefreshMode.Default, false, "Nfo,Stored")]
        [InlineData(MetadataRefreshMode.FullRefresh, false, "Nfo,Stored")]
        [InlineData(MetadataRefreshMode.FullRefresh, true, "Nfo,Online")]
        public async Task RefreshWithProviders_NfoWithDirectorOnly_KeepsActors(MetadataRefreshMode mode, bool replaceAll, string expected)
        {
            var library = new Mock<ILibraryManager>();
            library.Setup(i => i.GetPeople(It.IsAny<BaseItem>()))
                .Returns([new PersonInfo { Name = "Stored", Type = PersonKind.Actor }, new PersonInfo { Name = "Old", Type = PersonKind.Director }]);

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie(), People = [new PersonInfo { Name = "Nfo", Type = PersonKind.Director }] });

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie(), People = [new PersonInfo { Name = "Online", Type = PersonKind.Actor }] });

            var metadata = new MetadataResult<Movie> { Item = new Movie { Name = "Film" } };
            await new TestMetadataService(library.Object).RefreshWithProvidersInternal(
                metadata,
                new MovieInfo { Name = "Film" },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = mode,
                    ReplaceAllMetadata = replaceAll,
                    RemoveOldMetadata = replaceAll
                },
                mode == MetadataRefreshMode.Default ? [local.Object] : [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(expected, string.Join(',', metadata.People.Select(i => i.Name)));
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(true, true)]
        [InlineData(false, false)]
        public async Task RefreshWithProviders_EmptyEntryOfNfo_ClearsField(bool isEmpty, bool replaceAll)
        {
            var item = new Movie { Name = "Film", Overview = "stored", Genres = ["stored"] };
            item.SetProviderId(MetadataProvider.Tmdb, "1");

            var nfo = new Movie();
            nfo.SetProviderId(MetadataProvider.Tmdb, "1");
            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = nfo, EmptyEntries = isEmpty ? ["plot", "genre", "actor"] : [] });

            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie>
                {
                    HasMetadata = true,
                    Item = new Movie { Overview = "online", Genres = ["online"], Tagline = "online" },
                    People = [new PersonInfo { Name = "Actor", Type = PersonKind.Actor }, new PersonInfo { Name = "Director", Type = PersonKind.Director }]
                });

            var metadata = new MetadataResult<Movie> { Item = item };
            await new TestMetadataService().RefreshWithProvidersInternal(
                metadata,
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = replaceAll,
                    RemoveOldMetadata = replaceAll
                },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(isEmpty ? null : "stored", item.Overview);
            Assert.Equal(isEmpty ? string.Empty : "stored", string.Join(',', item.Genres));
            Assert.Equal("online", item.Tagline);
            Assert.Equal(isEmpty ? "Director" : "Actor,Director", string.Join(',', metadata.People.Select(i => i.Name)));
        }

        [Theory]
        [InlineData(true, null, true)]
        [InlineData(false, null, true)]
        [InlineData(true, "1", false)]
        [InlineData(true, "2", true)]
        public async Task RefreshWithProviders_LockedNfoWithoutTheIds_RemovesMatch(bool wasLocked, string? nfoId, bool isGone)
        {
            var item = new Movie { Name = "Online", IsLocked = wasLocked };
            item.SetProviderId(MetadataProvider.Tmdb, "1");

            var nfo = new Movie { Name = "Nfo", IsLocked = true };
            if (nfoId is not null)
            {
                nfo.SetProviderId(MetadataProvider.Tmdb, nfoId);
            }

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = nfo });

            var result = await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.Default },
                [local.Object]).ConfigureAwait(true);

            Assert.Equal(isGone, result.IsMatchGone);
            Assert.True(item.IsLocked);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RefreshWithProviders_Unmatched_AsksNoOnlineProvider(bool hasNfo)
        {
            var item = new Movie { Name = "File name", ProductionYear = 2001, IsLocked = !hasNfo };

            var nfo = new Movie { Overview = "nfo overview", IsLocked = true };
            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = hasNfo, Item = nfo });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");

            await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.FullRefresh, ReplaceAllMetadata = true, IsAutomated = false },
                [local.Object, remote.Object]).ConfigureAwait(true);

            remote.Verify(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()), Times.Never);
            Assert.True(item.IsUnmatched);
            Assert.Equal(hasNfo ? "nfo overview" : null, item.Overview);
            Assert.Empty(item.ProviderIds);
            Assert.Equal(2001, item.ProductionYear);
        }

        [Theory]
        [InlineData(MetadataRefreshMode.Default, false, false)]
        [InlineData(MetadataRefreshMode.FullRefresh, true, false)]
        [InlineData(MetadataRefreshMode.FullRefresh, false, false)]
        [InlineData(MetadataRefreshMode.ValidationOnly, false, false)]
        [InlineData(MetadataRefreshMode.Default, false, true)]
        [InlineData(MetadataRefreshMode.FullRefresh, true, true)]
        [InlineData(MetadataRefreshMode.FullRefresh, false, true)]
        public async Task RefreshWithProviders_Nfo_IsAlwaysTakenOverFirst(MetadataRefreshMode mode, bool replaceAll, bool isLocked)
        {
            var item = new Movie { Name = "Alt", Tagline = "Alt", NfoTicks = 1, IsLocked = isLocked, LockedFields = [MetadataField.Name] };
            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Name = "Neu", NfoTicks = 2 } });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Name = "Online", Overview = "Online" } });

            await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = mode, ReplaceAllMetadata = replaceAll },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.Equal(2, item.NfoTicks);
            Assert.Equal("Neu", item.Name);
            Assert.Equal("Alt", item.Tagline);
            Assert.Equal(isLocked || mode == MetadataRefreshMode.ValidationOnly ? null : "Online", item.Overview);
            Assert.Equal(isLocked, item.IsLocked);
        }

        [Fact]
        public async Task RefreshWithProviders_LockDeletedInNfo_IsUnlocked()
        {
            var item = new Movie { Name = "Alt", IsLocked = true };
            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, IsUnlocked = true, Item = new Movie() });

            await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.Default },
                [local.Object]).ConfigureAwait(true);

            Assert.False(item.IsLocked);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("tt0000001", true)]
        public async Task RefreshWithProviders_ReadOnlyNfo_AssignsNoOtherIds(string? nfoId, bool isAsked)
        {
            var item = new Movie { Name = "Alt" };
            var nfo = new Movie { Name = "NFO" };
            nfo.TrySetProviderId(MetadataProvider.Imdb, nfoId);
            var online = new Movie { Name = "Online", Overview = "Online" };
            online.SetProviderId(MetadataProvider.Tmdb, "1");

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = nfo });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = online });

            var result = await new TestMovieMetadataService(Mock.Of<IProviderManager>(i => i.IsMetadataFileReadOnly(item))).RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.FullRefresh, ReplaceAllMetadata = true },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.False(result.IsNewlyMatched);
            Assert.Equal("NFO", item.Name);
            Assert.Equal(isAsked ? "Online" : null, item.Overview);
            Assert.Equal(nfoId, item.GetProviderId(MetadataProvider.Imdb));
            Assert.Null(item.GetProviderId(MetadataProvider.Tmdb));
        }

        [Fact]
        public async Task RefreshWithProviders_UnlockedInNfo_SearchesAgain()
        {
            var item = new Movie { Name = "Eigener", IsLocked = true };
            var online = new Movie { Name = "Online", Overview = "online" };
            online.SetProviderId(MetadataProvider.Tmdb, "1");

            var local = new Mock<ILocalMetadataProvider<Movie>>(MockBehavior.Loose);
            local.Setup(p => p.Name).Returns("Local");
            local.Setup(p => p.GetMetadata(It.IsAny<ItemInfo>(), It.IsAny<IDirectoryService>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, IsUnlocked = true, Item = new Movie { Name = "Eigener" } });
            var remote = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            remote.Setup(p => p.Name).Returns("Remote");
            remote.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<Movie> { HasMetadata = true, Item = online });

            var result = await new TestMovieMetadataService().RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    IsAutomated = false
                },
                [local.Object, remote.Object]).ConfigureAwait(true);

            Assert.True(result.IsNewlyMatched);
            Assert.False(item.IsUnmatched);
            Assert.Equal("1", item.GetProviderId(MetadataProvider.Tmdb));
            Assert.Equal("Eigener", item.Name);
        }

        [Fact]
        public async Task RefreshWithProviders_ForeignProviderId_NotStored()
        {
            var item = new Movie { Name = "Test Movie" };

            var provider = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            provider.Setup(p => p.Name).Returns("Provider");
            provider.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    var found = new Movie { Name = "Test Movie" };
                    found.ProviderIds[MetadataProvider.Tmdb.ToString()] = "nm0000123";
                    found.ProviderIds[MetadataProvider.Imdb.ToString()] = "tt0113375";
                    return new MetadataResult<Movie> { HasMetadata = true, Item = found };
                });

            var service = new TestMetadataService();
            await service.RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true
                },
                [provider.Object]).ConfigureAwait(true);

            Assert.False(item.HasProviderId(MetadataProvider.Tmdb));
            Assert.Equal("tt0113375", item.GetProviderId(MetadataProvider.Imdb));
        }

        [Fact]
        public async Task RefreshWithProviders_ForeignProviderId_ReplacedInLookupInfo()
        {
            var item = new Movie { Name = "Test Movie" };
            var lookupInfo = new MovieInfo { Name = item.Name };
            lookupInfo.ProviderIds[MetadataProvider.Tmdb.ToString()] = "nm0000123";

            var answering = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            answering.Setup(p => p.Name).Returns("Answering");
            answering.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    var found = new Movie { Name = "Test Movie" };
                    found.ProviderIds[MetadataProvider.Tmdb.ToString()] = "12345";
                    return new MetadataResult<Movie> { HasMetadata = true, Item = found };
                });

            string? tmdbIdSeenBySecondProvider = null;
            var following = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            following.Setup(p => p.Name).Returns("Following");
            following.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync((MovieInfo info, CancellationToken _) =>
                {
                    tmdbIdSeenBySecondProvider = info.GetProviderId(MetadataProvider.Tmdb);
                    return new MetadataResult<Movie> { HasMetadata = false };
                });

            var service = new TestMetadataService();
            await service.RefreshWithProvidersInternal(
                new MetadataResult<Movie> { Item = item },
                lookupInfo,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = true
                },
                [answering.Object, following.Object]).ConfigureAwait(true);

            // The stored id cannot be a TMDb one, so the provider that still has to run must get the id
            // that was just found instead of failing on the same bad one.
            Assert.Equal("12345", tmdbIdSeenBySecondProvider);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RefreshWithProviders_ForeignPersonProviderId_NotStored(bool replaceAllMetadata)
        {
            var item = new Movie { Name = "Test Movie" };
            var existing = new MetadataResult<Movie> { Item = item };
            existing.AddPerson(new PersonInfo { Name = "Some Actor", Type = PersonKind.Actor });

            var provider = new Mock<IRemoteMetadataProvider<Movie, MovieInfo>>(MockBehavior.Loose);
            provider.Setup(p => p.Name).Returns("Provider");
            provider.Setup(p => p.GetMetadata(It.IsAny<MovieInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() =>
                {
                    var person = new PersonInfo { Name = "Some Actor", Type = PersonKind.Actor };
                    person.ProviderIds[MetadataProvider.Tmdb.ToString()] = "nm0000123";
                    person.ProviderIds[MetadataProvider.Imdb.ToString()] = "nm0000123";

                    var found = new MetadataResult<Movie> { HasMetadata = true, Item = new Movie { Name = "Test Movie" } };
                    found.AddPerson(person);
                    return found;
                });

            var service = new TestMetadataService();
            await service.RefreshWithProvidersInternal(
                existing,
                new MovieInfo { Name = item.Name },
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ReplaceAllMetadata = replaceAllMetadata
                },
                [provider.Object]).ConfigureAwait(true);

            var mergedPerson = Assert.Single(existing.People);
            Assert.False(mergedPerson.HasProviderId(MetadataProvider.Tmdb));
            Assert.Equal("nm0000123", mergedPerson.GetProviderId(MetadataProvider.Imdb));
        }

        [Theory]
        [InlineData(MetadataRefreshMode.FullRefresh, true)]
        [InlineData(MetadataRefreshMode.Default, false)]
        public async Task RefreshMetadata_ProvidersFoundNothing_PersistsRefreshDateOnFullRefresh(MetadataRefreshMode mode, bool expectSaved)
        {
            var item = new TestItem
            {
                Id = Guid.NewGuid(),
                Name = "Test Item",
                PreferredMetadataLanguage = "en",
                PreferredMetadataCountryCode = "US",
                DateLastRefreshed = DateTime.UtcNow.AddDays(-60),
                DateLastSaved = DateTime.UtcNow.AddDays(-60)
            };
            item.PresentationUniqueKey = item.CreatePresentationUniqueKey();

            var stampBefore = item.DateLastRefreshed;

            var provider = new Mock<IRemoteMetadataProvider<TestItem, ItemLookupInfo>>(MockBehavior.Loose);
            provider.Setup(p => p.Name).Returns("Provider");
            provider.Setup(p => p.GetMetadata(It.IsAny<ItemLookupInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<TestItem> { HasMetadata = false });

            var libraryManager = new Mock<ILibraryManager>(MockBehavior.Loose);
            libraryManager.Setup(l => l.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions());

            var providerManager = new Mock<IProviderManager>(MockBehavior.Loose);
            providerManager.Setup(p => p.GetImageProviders(It.IsAny<BaseItem>(), It.IsAny<ImageRefreshOptions>()))
                .Returns(Array.Empty<IImageProvider>());
            providerManager.Setup(p => p.GetMetadataProviders<TestItem>(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(new[] { (IMetadataProvider<TestItem>)provider.Object });
            providerManager.Setup(p => p.GetMetadataSavers(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(Array.Empty<IMetadataSaver>());

            var itemRepository = new Mock<IItemRepository>(MockBehavior.Loose);
            itemRepository.Setup(r => r.ItemExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);

            var service = new TestItemMetadataService(libraryManager.Object, providerManager.Object, itemRepository.Object);

            await service.RefreshMetadata(
                item,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = mode,
                    ImageRefreshMode = mode
                },
                CancellationToken.None).ConfigureAwait(true);

            // Nothing was found, so on a full refresh the advanced stamp is the only reason to write the row.
            Assert.Equal(expectSaved, item.Saved);

            if (expectSaved)
            {
                Assert.True(item.DateLastRefreshed > stampBefore);
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RefreshMetadata_CustomProviderThrew_LeavesRefreshDateAlone(bool providerThrows)
        {
            var item = new TestItem
            {
                Id = Guid.NewGuid(),
                Name = "Test Item",
                PreferredMetadataLanguage = "en",
                PreferredMetadataCountryCode = "US",
                DateLastRefreshed = DateTime.UtcNow.AddDays(-60),
                DateLastSaved = DateTime.UtcNow.AddDays(-60)
            };
            item.PresentationUniqueKey = item.CreatePresentationUniqueKey();

            var stampBefore = item.DateLastRefreshed;

            // Stands in for the probe provider, whose only other change monitor is the file's
            // modification time: if a throw is stamped as a completed refresh the item is never revisited.
            var provider = new Mock<ICustomMetadataProvider<TestItem>>(MockBehavior.Loose);
            provider.Setup(p => p.Name).Returns("Throwing Provider");
            provider.Setup(p => p.FetchAsync(It.IsAny<TestItem>(), It.IsAny<MetadataRefreshOptions>(), It.IsAny<CancellationToken>()))
                .Returns(providerThrows
                    ? Task.FromException<ItemUpdateType>(new InvalidOperationException("probe failed"))
                    : Task.FromResult(ItemUpdateType.None));

            var libraryManager = new Mock<ILibraryManager>(MockBehavior.Loose);
            libraryManager.Setup(l => l.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions());

            var providerManager = new Mock<IProviderManager>(MockBehavior.Loose);
            providerManager.Setup(p => p.GetImageProviders(It.IsAny<BaseItem>(), It.IsAny<ImageRefreshOptions>()))
                .Returns(Array.Empty<IImageProvider>());
            providerManager.Setup(p => p.GetMetadataProviders<TestItem>(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(new[] { (IMetadataProvider<TestItem>)provider.Object });
            providerManager.Setup(p => p.GetMetadataSavers(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(Array.Empty<IMetadataSaver>());

            var itemRepository = new Mock<IItemRepository>(MockBehavior.Loose);
            itemRepository.Setup(r => r.ItemExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);

            var service = new TestItemMetadataService(libraryManager.Object, providerManager.Object, itemRepository.Object);

            await service.RefreshMetadata(
                item,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ImageRefreshMode = MetadataRefreshMode.FullRefresh
                },
                CancellationToken.None).ConfigureAwait(true);

            Assert.Equal(providerThrows, item.DateLastRefreshed == stampBefore);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task RefreshMetadata_ImageProviderThrew_LeavesRefreshDateAlone(bool providerThrows)
        {
            var item = NewStampedTestItem();
            var stampBefore = item.DateLastRefreshed;

            var imageProvider = new Mock<IDynamicImageProvider>(MockBehavior.Loose);
            imageProvider.Setup(p => p.Name).Returns("Throwing Image Provider");
            imageProvider.Setup(p => p.GetSupportedImages(It.IsAny<BaseItem>())).Returns(new[] { ImageType.Primary });
            imageProvider.Setup(p => p.GetImage(It.IsAny<BaseItem>(), ImageType.Primary, It.IsAny<CancellationToken>()))
                .Returns(providerThrows
                    ? Task.FromException<DynamicImageResponse>(new InvalidOperationException("image fetch failed"))
                    : Task.FromResult(new DynamicImageResponse { HasImage = false }));

            var providerManager = NewProviderManager(imageProviders: [imageProvider.Object]);

            var service = NewService(providerManager);

            await service.RefreshMetadata(
                item,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ImageRefreshMode = MetadataRefreshMode.FullRefresh
                },
                CancellationToken.None).ConfigureAwait(true);

            Assert.Equal(providerThrows, item.DateLastRefreshed == stampBefore);
        }

        [Fact]
        public async Task RefreshMetadata_LocalImageValidationThrew_LeavesRefreshDateAlone()
        {
            var item = NewStampedTestItem();
            var stampBefore = item.DateLastRefreshed;

            // A throw here skips the remote image stage altogether, so no image work happened at all.
            var localImageProvider = new Mock<ILocalImageProvider>(MockBehavior.Loose);
            localImageProvider.Setup(p => p.Name).Returns("Throwing Local Image Provider");
            localImageProvider.Setup(p => p.GetImages(It.IsAny<BaseItem>(), It.IsAny<IDirectoryService>()))
                .Throws(new UnauthorizedAccessException("metadata folder is not readable"));

            var providerManager = NewProviderManager(imageProviders: [localImageProvider.Object]);

            var service = NewService(providerManager);

            await service.RefreshMetadata(
                item,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>())
                {
                    MetadataRefreshMode = MetadataRefreshMode.FullRefresh,
                    ImageRefreshMode = MetadataRefreshMode.FullRefresh
                },
                CancellationToken.None).ConfigureAwait(true);

            Assert.Equal(stampBefore, item.DateLastRefreshed);
        }

        [Fact]
        public async Task RefreshMetadata_NewPeople_AreStoredBeforeTheNfoIsWritten()
        {
            var item = NewStampedTestItem();
            var provider = new Mock<IRemoteMetadataProvider<TestItem, ItemLookupInfo>>(MockBehavior.Loose);
            provider.Setup(p => p.Name).Returns("Provider");
            provider.Setup(p => p.GetMetadata(It.IsAny<ItemLookupInfo>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MetadataResult<TestItem> { HasMetadata = true, Item = new TestItem(), People = [new PersonInfo { Name = "Jemand" }] });

            bool? wasSaved = null;
            var libraryManager = new Mock<ILibraryManager>(MockBehavior.Loose);
            libraryManager.Setup(l => l.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions());
            libraryManager.Setup(l => l.UpdatePeopleAsync(item, It.IsAny<IReadOnlyList<PersonInfo>>(), It.IsAny<CancellationToken>()))
                .Callback(() => wasSaved = item.Saved)
                .Returns(Task.CompletedTask);
            var itemRepository = new Mock<IItemRepository>(MockBehavior.Loose);
            itemRepository.Setup(r => r.ItemExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);

            await new TestItemMetadataService(libraryManager.Object, NewProviderManager([provider.Object]).Object, itemRepository.Object).RefreshMetadata(
                item,
                new MetadataRefreshOptions(Mock.Of<IDirectoryService>()) { MetadataRefreshMode = MetadataRefreshMode.FullRefresh },
                CancellationToken.None).ConfigureAwait(true);

            Assert.False(wasSaved);
            Assert.True(item.Saved);
        }

        private static TestItem NewStampedTestItem()
        {
            var item = new TestItem
            {
                Id = Guid.NewGuid(),
                Name = "Test Item",
                PreferredMetadataLanguage = "en",
                PreferredMetadataCountryCode = "US",
                DateLastRefreshed = DateTime.UtcNow.AddDays(-60),
                DateLastSaved = DateTime.UtcNow.AddDays(-60)
            };
            item.PresentationUniqueKey = item.CreatePresentationUniqueKey();
            return item;
        }

        private static Mock<IProviderManager> NewProviderManager(
            IMetadataProvider<TestItem>[]? metadataProviders = null,
            IImageProvider[]? imageProviders = null)
        {
            var providerManager = new Mock<IProviderManager>(MockBehavior.Loose);
            providerManager.Setup(p => p.GetImageProviders(It.IsAny<BaseItem>(), It.IsAny<ImageRefreshOptions>()))
                .Returns(imageProviders ?? Array.Empty<IImageProvider>());
            providerManager.Setup(p => p.GetMetadataProviders<TestItem>(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(metadataProviders ?? Array.Empty<IMetadataProvider<TestItem>>());
            providerManager.Setup(p => p.GetMetadataSavers(It.IsAny<BaseItem>(), It.IsAny<LibraryOptions>()))
                .Returns(Array.Empty<IMetadataSaver>());
            return providerManager;
        }

        private static TestItemMetadataService NewService(Mock<IProviderManager> providerManager)
        {
            var libraryManager = new Mock<ILibraryManager>(MockBehavior.Loose);
            libraryManager.Setup(l => l.GetLibraryOptions(It.IsAny<BaseItem>())).Returns(new LibraryOptions());

            var itemRepository = new Mock<IItemRepository>(MockBehavior.Loose);
            itemRepository.Setup(r => r.ItemExistsAsync(It.IsAny<Guid>())).ReturnsAsync(true);

            return new TestItemMetadataService(libraryManager.Object, providerManager.Object, itemRepository.Object);
        }

        /// <summary>
        /// Stands in for a real item so the refresh stays off the shared BaseItem statics, which other
        /// test classes in this assembly overwrite while xUnit runs them in parallel.
        /// </summary>
        internal sealed class TestItem : BaseItem
        {
            public bool Saved { get; private set; }

            public override bool SupportsPeople => true;

            public override bool RequiresRefresh() => false;

            public override bool IsSaveLocalMetadataEnabled() => false;

            public override string CreatePresentationUniqueKey() => Id.ToString("N", CultureInfo.InvariantCulture);

            public override ItemUpdateType OnMetadataChanged() => ItemUpdateType.None;

            public override bool BeforeMetadataRefresh(bool replaceAllMetadata) => false;

            public override Task UpdateToRepositoryAsync(ItemUpdateType updateReason, CancellationToken cancellationToken)
            {
                Saved = true;
                return Task.CompletedTask;
            }
        }

        private sealed class TestMetadataService : MetadataService<Movie, MovieInfo>
        {
            public TestMetadataService(ILibraryManager? libraryManager = null)
                : base(
                    Mock.Of<IServerConfigurationManager>(),
                    NullLogger<MetadataService<Movie, MovieInfo>>.Instance,
                    Mock.Of<IProviderManager>(),
                    Mock.Of<IFileSystem>(),
                    libraryManager ?? Mock.Of<ILibraryManager>(),
                    Mock.Of<IExternalDataManager>(),
                    Mock.Of<IItemRepository>())
            {
            }

            public Task<RefreshResult> RefreshWithProvidersInternal(
                MetadataResult<Movie> metadata,
                MovieInfo id,
                MetadataRefreshOptions options,
                ICollection<IMetadataProvider> providers,
                bool isSavingMetadata = false)
                => RefreshWithProviders(metadata, id, options, providers, ImageProvider, isSavingMetadata, CancellationToken.None);
        }

        private sealed class TestVideoMetadataService : VideoMetadataService
        {
            public TestVideoMetadataService()
                : base(
                    Mock.Of<IServerConfigurationManager>(),
                    NullLogger<VideoMetadataService>.Instance,
                    Mock.Of<IProviderManager>(),
                    Mock.Of<IFileSystem>(),
                    Mock.Of<ILibraryManager>(),
                    Mock.Of<IExternalDataManager>(),
                    Mock.Of<IItemRepository>())
            {
            }

            public Task<RefreshResult> RefreshWithProvidersInternal(MetadataResult<Video> metadata, MetadataRefreshOptions options, ICollection<IMetadataProvider> providers)
                => RefreshWithProviders(metadata, new ItemLookupInfo { Name = metadata.Item.Name }, options, providers, ImageProvider, false, CancellationToken.None);
        }

        private sealed class TestMovieMetadataService : MovieMetadataService
        {
            public TestMovieMetadataService(IProviderManager? providerManager = null)
                : base(
                    Mock.Of<IServerConfigurationManager>(),
                    NullLogger<MovieMetadataService>.Instance,
                    providerManager ?? Mock.Of<IProviderManager>(),
                    Mock.Of<IFileSystem>(),
                    Mock.Of<ILibraryManager>(),
                    Mock.Of<IExternalDataManager>(),
                    Mock.Of<IItemRepository>())
            {
            }

            public Task<RefreshResult> RefreshWithProvidersInternal(
                MetadataResult<Movie> metadata,
                MovieInfo id,
                MetadataRefreshOptions options,
                ICollection<IMetadataProvider> providers)
                => RefreshWithProviders(metadata, id, options, providers, ImageProvider, false, CancellationToken.None);
        }

        private sealed class TestItemMetadataService : MetadataService<TestItem, ItemLookupInfo>
        {
            public TestItemMetadataService(ILibraryManager libraryManager, IProviderManager providerManager, IItemRepository itemRepository)
                : base(
                    Mock.Of<IServerConfigurationManager>(),
                    NullLogger<MetadataService<TestItem, ItemLookupInfo>>.Instance,
                    providerManager,
                    Mock.Of<IFileSystem>(),
                    libraryManager,
                    Mock.Of<IExternalDataManager>(),
                    itemRepository)
            {
            }
        }
    }
}
