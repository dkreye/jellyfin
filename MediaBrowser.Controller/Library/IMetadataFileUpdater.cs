using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediaBrowser.Controller.Collections;
using MediaBrowser.Controller.Entities;

namespace MediaBrowser.Controller.Library;

/// <summary>
/// A saver that never writes an existing file anew, but can change single entries of it.
/// </summary>
public interface IMetadataFileUpdater : IMetadataFileSaver
{
    /// <summary>
    /// Gets a value indicating whether the item has a file that may be written.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether there is a file and it is not read-only.</returns>
    bool HasWritableFile(BaseItem item);

    /// <summary>
    /// Gets a value indicating whether the item has no file yet, but could get one.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>Whether there is no file and its folder is not read-only.</returns>
    bool CanCreateFile(BaseItem item);

    /// <summary>
    /// Gets the entries a file of the item would have now.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="people">The people of the item, or null for the stored ones.</param>
    /// <returns>The entries.</returns>
    XElement GetContent(BaseItem item, IReadOnlyList<PersonInfo>? people = null);

    /// <summary>
    /// Changes the existing file of an item. Everything else in it stays as it is.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="previous">The entries before an edit, to write only what differs now. Null if the item was identified: then all entries that describe the title are replaced.</param>
    /// <param name="idKeys">The keys of the providers that may have an id in the file, in addition to the usual ones.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task UpdateAsync(BaseItem item, XElement? previous, IEnumerable<string>? idKeys, CancellationToken cancellationToken);

    /// <summary>
    /// Gets the entries of the existing file that an edit would contradict. All ids count, even if the file does not have them.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="previous">The entries before the edit.</param>
    /// <param name="current">The entries now.</param>
    /// <returns>The names of the entries.</returns>
    IReadOnlyList<string> GetContradictions(BaseItem item, XElement previous, XElement current);

    /// <summary>
    /// Adds the ids and the other entries that describe the title to the existing file of an item, if it does not have them yet.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task AddMissingAsync(BaseItem item, CancellationToken cancellationToken);

    /// <summary>
    /// Removes a wrong match from the existing file of an item: all ids, and the entries that are those of the match.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="match">The entries of the match, or null if they are not known.</param>
    /// <param name="idKeys">The keys of the providers that may have an id in the file, in addition to the usual ones.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task RemoveMatchAsync(BaseItem item, XElement? match, IEnumerable<string>? idKeys, CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the collection of a former match in the existing file of an item. Those with the same name are made one.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="former">The collection to remove, or null.</param>
    /// <param name="current">The collection to add, or null.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task ReplaceCollectionAsync(BaseItem item, OnlineCollection? former, OnlineCollection? current, CancellationToken cancellationToken);

    /// <summary>
    /// Adds a collection to the file of an item, which is written if there is none yet.
    /// </summary>
    /// <param name="item">The item, an <see cref="IHasNfoCollections"/>.</param>
    /// <param name="name">The name of the collection.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Whether a new file was written. Then the item has changed as well and has to be stored, else the next scan reads the file.</returns>
    Task<bool> AddCollectionAsync(BaseItem item, string name, CancellationToken cancellationToken);
}
