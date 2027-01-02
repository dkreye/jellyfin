#nullable disable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Jellyfin.Database.Implementations.Entities;
using MediaBrowser.Controller.Dto;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Entities
{
    /// <summary>
    /// A title of which the library can hold several editions, told apart by name.
    /// </summary>
    public partial interface IHasEdition
    {
        /// <summary>
        /// Gets or sets the edition, e.g. "Director's Cut". Null for the standard edition.
        /// </summary>
        /// <value>The edition.</value>
        string Edition { get; set; }

        /// <summary>
        /// Reads the edition from an "{edition-X}" tag in the path.
        /// </summary>
        /// <returns>The edition, or null if there is no such tag.</returns>
        string GetEditionFromPath();

        /// <summary>
        /// Reads the edition from an "{edition-X}" tag in a file or folder name.
        /// </summary>
        /// <param name="name">The name.</param>
        /// <returns>The edition, or null if there is no such tag.</returns>
        static string ReadTag(string name)
        {
            var match = EditionRegex().Match(name ?? string.Empty);
            var edition = match.Success ? match.Groups[1].Value.Trim() : null;
            return string.IsNullOrEmpty(edition) ? null : edition;
        }

        /// <summary>
        /// Gets all editions of a title: those of its kind in the same library sharing its TMDb, IMDb or TVDB id.
        /// </summary>
        /// <param name="item">The title.</param>
        /// <param name="user">The user that has to have access, or null.</param>
        /// <param name="options">The options for the query.</param>
        /// <returns>The editions including the title itself, the standard edition first.</returns>
        static IReadOnlyList<BaseItem> GetEditions(BaseItem item, User user, DtoOptions options)
        {
            var providerIds = new Dictionary<string, string>();
            foreach (var provider in new[] { MetadataProvider.Tmdb, MetadataProvider.Imdb, MetadataProvider.Tvdb })
            {
                if (item.TryGetProviderId(provider, out var id))
                {
                    providerIds[provider.ToString()] = id;
                }
            }

            if (providerIds.Count == 0)
            {
                return [item];
            }

            var libraries = BaseItem.LibraryManager.GetCollectionFolders(item).ToList<BaseItem>();
            if (libraries.Count == 0)
            {
                return [item];
            }

            var query = new InternalItemsQuery(user)
            {
                IncludeItemTypes = [item.GetBaseItemKind()],
                HasAnyProviderId = providerIds,
                Recursive = true,
                DtoOptions = options
            };
            return BaseItem.LibraryManager.GetItemList(query, libraries)
                .OrderBy(i => !string.IsNullOrEmpty(((IHasEdition)i).Edition))
                .ThenBy(i => ((IHasEdition)i).Edition, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        [GeneratedRegex(@"\{edition-([^}]+)\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex EditionRegex();
    }
}
