#nullable disable

using System.Text.RegularExpressions;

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

        [GeneratedRegex(@"\{edition-([^}]+)\}", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
        private static partial Regex EditionRegex();
    }
}
