using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Api.Extensions;
using Jellyfin.Api.Helpers;
using Jellyfin.Api.ModelBinders;
using Jellyfin.Data.Enums;
using Jellyfin.Extensions;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Model.Dto;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Querying;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Api.Controllers;

/// <summary>
/// Movies controller.
/// </summary>
[Authorize]
[Tags("Movie")]
public class MoviesController : BaseJellyfinApiController
{
    private readonly IUserManager _userManager;
    private readonly ILibraryManager _libraryManager;
    private readonly IDtoService _dtoService;
    private readonly ISimilarItemsManager _similarItemsManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="MoviesController"/> class.
    /// </summary>
    /// <param name="userManager">Instance of the <see cref="IUserManager"/> interface.</param>
    /// <param name="libraryManager">Instance of the <see cref="ILibraryManager"/> interface.</param>
    /// <param name="dtoService">Instance of the <see cref="IDtoService"/> interface.</param>
    /// <param name="similarItemsManager">Instance of the <see cref="ISimilarItemsManager"/> interface.</param>
    public MoviesController(
        IUserManager userManager,
        ILibraryManager libraryManager,
        IDtoService dtoService,
        ISimilarItemsManager similarItemsManager)
    {
        _userManager = userManager;
        _libraryManager = libraryManager;
        _dtoService = dtoService;
        _similarItemsManager = similarItemsManager;
    }

    /// <summary>
    /// Gets movie recommendations.
    /// </summary>
    /// <param name="userId">Optional. Filter by user id, and attach user data.</param>
    /// <param name="parentId">Specify this to localize the search to a specific item or folder. Omit to use the root.</param>
    /// <param name="fields">Optional. The fields to return.</param>
    /// <param name="categoryLimit">The max number of categories to return.</param>
    /// <param name="itemLimit">The max number of items to return per category.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <response code="200">Movie recommendations returned.</response>
    /// <returns>The list of movie recommendations.</returns>
    [HttpGet("Recommendations")]
    public async Task<ActionResult<IEnumerable<RecommendationDto>>> GetMovieRecommendations(
        [FromQuery] Guid? userId,
        [FromQuery] Guid? parentId,
        [FromQuery, ModelBinder(typeof(CommaDelimitedCollectionModelBinder))] ItemFields[] fields,
        [FromQuery] int categoryLimit = 5,
        [FromQuery] int itemLimit = 8,
        CancellationToken cancellationToken = default)
    {
        userId = RequestHelpers.GetUserId(User, userId);
        var user = userId.IsNullOrEmpty()
            ? null
            : _userManager.GetUserById(userId.Value);
        var dtoOptions = new DtoOptions { Fields = fields };

        var recommendations = await _similarItemsManager
            .GetMovieRecommendationsAsync(user, parentId ?? Guid.Empty, categoryLimit, itemLimit, dtoOptions, cancellationToken)
            .ConfigureAwait(false);

        return Ok(recommendations.Select(r => new RecommendationDto
        {
            BaselineItemName = r.BaselineItemName,
            CategoryId = r.CategoryId,
            RecommendationType = r.RecommendationType,
            Items = _dtoService.GetBaseItemDtos(r.Items, dtoOptions, user)
        }));
    }

    /// <summary>
    /// Gets all editions of a movie or series: the titles of its kind in the same library sharing its TMDb, IMDb or TVDB id.
    /// </summary>
    /// <param name="itemId">The id of the movie or series.</param>
    /// <param name="userId">Optional. Filter by user id, and attach user data.</param>
    /// <param name="fields">Optional. The fields to return.</param>
    /// <response code="200">Editions returned, the requested movie included, the standard edition first.</response>
    /// <response code="404">Movie or series not found.</response>
    /// <returns>The editions of the movie or series.</returns>
    [HttpGet("{itemId}/Editions")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public ActionResult<QueryResult<BaseItemDto>> GetMovieEditions(
        [FromRoute, Required] Guid itemId,
        [FromQuery] Guid? userId,
        [FromQuery, ModelBinder(typeof(CommaDelimitedCollectionModelBinder))] ItemFields[] fields)
    {
        userId = RequestHelpers.GetUserId(User, userId);
        var user = userId.IsNullOrEmpty()
            ? null
            : _userManager.GetUserById(userId.Value);
        var item = _libraryManager.GetItemById<BaseItem>(itemId, user);
        if (item is not IHasEdition)
        {
            return NotFound();
        }

        var dtoOptions = new DtoOptions { Fields = fields };
        var providerIds = new Dictionary<string, string>();
        foreach (var provider in new[] { MediaBrowser.Model.Entities.MetadataProvider.Tmdb, MediaBrowser.Model.Entities.MetadataProvider.Imdb, MediaBrowser.Model.Entities.MetadataProvider.Tvdb })
        {
            if (item.TryGetProviderId(provider, out var id))
            {
                providerIds[provider.ToString()] = id;
            }
        }

        IReadOnlyList<BaseItem> editions = [item];
        var libraries = _libraryManager.GetCollectionFolders(item).ToList<BaseItem>();
        if (providerIds.Count > 0 && libraries.Count > 0)
        {
            var query = new InternalItemsQuery(user)
            {
                IncludeItemTypes = [item.GetBaseItemKind()],
                HasAnyProviderId = providerIds,
                Recursive = true,
                DtoOptions = dtoOptions
            };
            editions = _libraryManager.GetItemList(query, libraries)
                .OrderBy(i => !string.IsNullOrEmpty(((IHasEdition)i).Edition))
                .ThenBy(i => ((IHasEdition)i).Edition, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return new QueryResult<BaseItemDto>(_dtoService.GetBaseItemDtos(editions, dtoOptions, user));
    }
}
