using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Common.Net;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Globalization;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.Logging;

namespace MediaBrowser.Providers.Plugins.MdbList;

/// <summary>
/// Fetches the ratings of movies and series (IMDb, Rotten Tomatoes, ...) from MDBList.
/// Needs an API key in the environment variable <see cref="ApiKeyVariable"/>.
/// </summary>
public class MdbListRatingsTask : IScheduledTask
{
    /// <summary>
    /// The environment variable holding the MDBList API key.
    /// </summary>
    public const string ApiKeyVariable = "JELLYFIN_MDBLIST_APIKEY";

    // A free key allows 1000 requests a day; leave some for other tools using the same key
    private const int MaxRequestsPerRun = 800;

    private static readonly TimeSpan _maxAge = TimeSpan.FromDays(30);

    // MDBList source => our source and the scale MDBList reports its value on
    private static readonly Dictionary<string, (string Source, double Scale)> _sources = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tomatoes"] = ("rottenTomatoesCritic", 100),
        ["popcorn"] = ("rottenTomatoesAudience", 100),
        ["tomatoesaudience"] = ("rottenTomatoesAudience", 100),
        ["imdb"] = ("imdb", 10)
    };

    private readonly ILogger<MdbListRatingsTask> _logger;
    private readonly ILibraryManager _libraryManager;
    private readonly ILocalizationManager _localization;
    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="MdbListRatingsTask"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="localization">The localization manager.</param>
    /// <param name="httpClientFactory">The HTTP client factory.</param>
    public MdbListRatingsTask(
        ILogger<MdbListRatingsTask> logger,
        ILibraryManager libraryManager,
        ILocalizationManager localization,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _libraryManager = libraryManager;
        _localization = localization;
        _httpClientFactory = httpClientFactory;
    }

    /// <inheritdoc />
    public string Name => "MDBList: Bewertungen abrufen";

    /// <inheritdoc />
    public string Description => $"Holt IMDb und Rotten Tomatoes (Kritiker und Publikum) für Filme und Serien. Braucht {ApiKeyVariable}; höchstens {MaxRequestsPerRun} Abfragen je Lauf.";

    /// <inheritdoc />
    public string Key => "MdbListRatings";

    /// <inheritdoc />
    public string Category => _localization.GetLocalizedString("TasksLibraryCategory");

    /// <summary>
    /// Reads the ratings out of an MDBList title.
    /// </summary>
    /// <param name="title">The MDBList response.</param>
    /// <returns>The known ratings on a 0-10 scale.</returns>
    public static IReadOnlyList<ItemRating> ParseRatings(JsonElement title)
    {
        var result = new List<ItemRating>();
        if (title.ValueKind != JsonValueKind.Object
            || !title.TryGetProperty("ratings", out var ratings)
            || ratings.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var rating in ratings.EnumerateArray())
        {
            if (rating.ValueKind != JsonValueKind.Object
                || !rating.TryGetProperty("source", out var source)
                || source.ValueKind != JsonValueKind.String
                || !_sources.TryGetValue(source.GetString()!, out var known)
                || !rating.TryGetProperty("value", out var valueElement)
                || valueElement.ValueKind != JsonValueKind.Number)
            {
                continue;
            }

            // 0 stands for "not rated yet"
            var value = valueElement.GetDouble();
            if (value <= 0 || value > known.Scale || result.Exists(i => i.Source == known.Source))
            {
                continue;
            }

            int? votes = rating.TryGetProperty("votes", out var votesElement)
                && votesElement.ValueKind == JsonValueKind.Number
                && votesElement.TryGetInt32(out var count)
                && count > 0
                    ? count
                    : null;

            result.Add(new ItemRating { Source = known.Source, Value = Math.Round(value * 10 / known.Scale, 2), Votes = votes });
        }

        return result;
    }

    /// <inheritdoc />
    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers()
    {
        return
        [
            new TaskTriggerInfo
            {
                Type = TaskTriggerInfoType.DailyTrigger,
                TimeOfDayTicks = TimeSpan.FromHours(5).Ticks
            }
        ];
    }

    /// <inheritdoc />
    public async Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var apiKey = Environment.GetEnvironmentVariable(ApiKeyVariable);
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogInformation("No MDBList ratings: {Variable} is not set", ApiKeyVariable);
            return;
        }

        // Editions of a movie share their ids and therefore one request. Never fetched titles first, then the oldest.
        var due = DateTime.UtcNow - _maxAge;
        var titles = _libraryManager.GetItemList(new InternalItemsQuery
            {
                IncludeItemTypes = [BaseItemKind.Movie, BaseItemKind.Series],
                IsVirtualItem = false,
                Recursive = true
            })
            .Select(i => (i.Id, Date: i.DateRatingsRefreshed ?? DateTime.MinValue, Path: GetRequestPath(i)))
            .Where(i => i.Path is not null)
            .GroupBy(i => i.Path!, StringComparer.Ordinal)
            .Select(g => (Path: g.Key, Date: g.Min(i => i.Date), Ids: g.Select(i => i.Id).ToArray()))
            .Where(t => t.Date < due)
            .OrderBy(t => t.Date)
            .ToList();

        var count = Math.Min(titles.Count, MaxRequestsPerRun);
        var client = _httpClientFactory.CreateClient(NamedClient.Default);
        var done = 0;
        var failures = 0;
        for (; done < count; done++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var title = titles[done];

            IReadOnlyList<ItemRating>? ratings;
            try
            {
                using var response = await client
                    .GetAsync(new Uri($"https://api.mdblist.com{title.Path}?apikey={Uri.EscapeDataString(apiKey.Trim())}"), cancellationToken)
                    .ConfigureAwait(false);
                if (response.StatusCode is HttpStatusCode.TooManyRequests)
                {
                    _logger.LogInformation("The daily MDBList limit is reached, continuing with the next run");
                    break;
                }

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    _logger.LogError("MDBList rejected the API key in {Variable} ({Status})", ApiKeyVariable, response.StatusCode);
                    break;
                }

                if (response.StatusCode is HttpStatusCode.NotFound)
                {
                    // Unknown to MDBList: keep what is there and ask again when it is due
                    ratings = null;
                }
                else
                {
                    response.EnsureSuccessStatusCode();
                    ratings = ParseRatings(await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false));
                }

                failures = 0;
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                _logger.LogWarning("MDBList request {Path} failed: {Message}", title.Path, ex.Message);
                if (++failures >= 5)
                {
                    _logger.LogError("MDBList is not reachable, continuing with the next run");
                    break;
                }

                continue;
            }

            foreach (var id in title.Ids)
            {
                // The instance the server works with, not the copy the query returned
                if (_libraryManager.GetItemById(id) is not { } item)
                {
                    continue;
                }

                if (ratings is { Count: > 0 })
                {
                    item.Ratings = ItemRating.Merge(item.Ratings?.Where(i => i.Source == ItemRating.NfoSource), ratings);
                }

                item.DateRatingsRefreshed = DateTime.UtcNow;
                await _libraryManager.UpdateItemAsync(item, item.GetParent(), ItemUpdateType.MetadataImport, cancellationToken).ConfigureAwait(false);
            }

            progress.Report(100d * (done + 1) / count);
        }

        _logger.LogInformation("MDBList ratings: {Done} titles processed, {Remaining} still due", done, titles.Count - done);
        progress.Report(100);
    }

    private static string? GetRequestPath(BaseItem item)
    {
        var type = item is MediaBrowser.Controller.Entities.TV.Series ? "show" : "movie";
        if (item.TryGetProviderId(MetadataProvider.Imdb, out var imdb))
        {
            return $"/imdb/{type}/{Uri.EscapeDataString(imdb)}";
        }

        return item.TryGetProviderId(MetadataProvider.Tmdb, out var tmdb)
            ? $"/tmdb/{type}/{Uri.EscapeDataString(tmdb)}"
            : null;
    }
}
