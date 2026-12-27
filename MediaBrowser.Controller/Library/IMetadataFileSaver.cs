#pragma warning disable CS1591

using MediaBrowser.Controller.Entities;

namespace MediaBrowser.Controller.Library
{
    public interface IMetadataFileSaver : IMetadataSaver
    {
        /// <summary>
        /// Gets the save path.
        /// </summary>
        /// <param name="item">The item.</param>
        /// <returns>System.String.</returns>
        string GetSavePath(BaseItem item);

        /// <summary>
        /// Checks whether the item already has a file that must stay as it is.
        /// </summary>
        /// <param name="item">The item.</param>
        /// <returns><c>true</c> if nothing may be saved; otherwise <c>false</c>.</returns>
        bool HasFileToKeep(BaseItem item) => false;
    }
}
