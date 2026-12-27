#pragma warning disable CS1591

using System;
using System.IO;
using System.Linq;
using Emby.Naming.Book;
using Jellyfin.Data.Enums;
using Jellyfin.Extensions;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Controller.Resolvers;

namespace Emby.Server.Implementations.Library.Resolvers.Books
{
    public class BookResolver : ItemResolver<Book>
    {
        private readonly string[] _validExtensions = { ".azw", ".azw3", ".cb7", ".cbr", ".cbt", ".cbz", ".epub", ".mobi", ".pdf" };

        private readonly IDirectoryService _directoryService;

        public BookResolver(IDirectoryService directoryService)
        {
            _directoryService = directoryService;
        }

        protected override Book? Resolve(ItemResolveArgs args)
        {
            var collectionType = args.GetCollectionType();

            // Only process items that are in a collection folder containing books
            if (collectionType != CollectionType.books)
            {
                return null;
            }

            // Unlike upstream a directory is never turned into the only book it contains: it would vanish from the
            // folder view, along with everything in its subdirectories
            if (args.IsDirectory || !IsBook(args.Path))
            {
                return null;
            }

            var directory = Path.GetDirectoryName(args.Path);
            var isOnlyBook = directory is not null
                && args.Parent?.IsTopParent != true
                && _directoryService.GetFiles(directory).Count(i => IsBook(i.FullName)) == 1;
            var result = BookFileNameParser.Parse(Path.GetFileNameWithoutExtension(args.Path));

            return new Book
            {
                Path = args.Path,
                Name = result.Name ?? string.Empty,
                IndexNumber = result.Index,
                ParentIndexNumber = result.ParentIndex,
                ProductionYear = result.Year,
                SeriesName = result.SeriesName ?? (isOnlyBook ? string.Empty : Path.GetFileName(directory)),

                // The cover and metadata files of the directory belong to its only book
                IsInMixedFolder = !isOnlyBook,
            };
        }

        private bool IsBook(string path)
            => _validExtensions.Contains(Path.GetExtension(path.AsSpan()), StringComparison.OrdinalIgnoreCase);
    }
}
