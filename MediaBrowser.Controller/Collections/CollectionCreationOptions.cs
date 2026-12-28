#nullable disable

#pragma warning disable CS1591

using System;
using System.Collections.Generic;
using MediaBrowser.Model.Entities;

namespace MediaBrowser.Controller.Collections
{
    public class CollectionCreationOptions : IHasProviderIds
    {
        public CollectionCreationOptions()
        {
            ProviderIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            ItemIdList = Array.Empty<string>();
            UserIds = Array.Empty<Guid>();
        }

        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the name of the folder. The default is made from the name of the collection.
        /// </summary>
        public string FolderName { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to add the collection to the NFO of the items. The default is for plugins.
        /// </summary>
        public bool SaveToNfo { get; set; } = true;

        public Guid? ParentId { get; set; }

        public bool IsLocked { get; set; }

        public Dictionary<string, string> ProviderIds { get; set; }

        public IReadOnlyList<string> ItemIdList { get; set; }

        public IReadOnlyList<Guid> UserIds { get; set; }
    }
}
