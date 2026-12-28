using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using MediaBrowser.Controller.Entities;

namespace MediaBrowser.Controller.Library;

/// <summary>
/// A saver that never writes an existing file anew, but can change single entries of it.
/// </summary>
public interface IMetadataFileUpdater : IMetadataFileSaver
{
    /// <summary>
    /// Gets the entries a file of the item would have now.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The entries.</returns>
    XElement GetContent(BaseItem item);

    /// <summary>
    /// Changes the existing file of an item. Everything else in it stays as it is.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <param name="previous">The entries before an edit, to write only what differs now. Null if the item was identified: then all entries that describe the title are replaced.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The task.</returns>
    Task UpdateAsync(BaseItem item, XElement? previous, CancellationToken cancellationToken);
}
