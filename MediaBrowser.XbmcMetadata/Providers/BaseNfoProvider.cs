#pragma warning disable CS1591

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.IO;
using MediaBrowser.XbmcMetadata.Savers;

namespace MediaBrowser.XbmcMetadata.Providers
{
    public abstract class BaseNfoProvider<T> : ILocalMetadataProvider<T>, IHasItemChangeMonitor
        where T : BaseItem, new()
    {
        private readonly IFileSystem _fileSystem;

        protected BaseNfoProvider(IFileSystem fileSystem)
        {
            _fileSystem = fileSystem;
        }

        /// <inheritdoc />
        public string Name => BaseNfoSaver.SaverName;

        /// <summary>
        /// Gets a value indicating whether the file is that of the item and not of its parent. Only this one can be tracked.
        /// </summary>
        protected virtual bool IsFileOfItem => true;

        /// <inheritdoc />
        public Task<MetadataResult<T>> GetMetadata(
            ItemInfo info,
            IDirectoryService directoryService,
            CancellationToken cancellationToken)
        {
            var result = new MetadataResult<T>();

            var file = GetXmlFile(info, directoryService);

            if (file is null)
            {
                return Task.FromResult(result);
            }

            var path = file.FullName;

            try
            {
                result.Item = new T
                {
                    IndexNumber = info.IndexNumber
                };

                Fetch(result, path, cancellationToken);
                if (IsFileOfItem)
                {
                    result.EmptyEntries = GetEmptyEntries(path);
                    result.Item.NfoTicks = _fileSystem.GetLastWriteTimeUtc(file).Ticks;
                }

                result.HasMetadata = true;
            }
            catch (FileNotFoundException)
            {
                result.HasMetadata = false;
            }
            catch (IOException)
            {
                result.HasMetadata = false;
            }

            return Task.FromResult(result);
        }

        /// <inheritdoc />
        public bool HasChanged(BaseItem item, IDirectoryService directoryService)
        {
            var file = GetXmlFile(new ItemInfo(item), directoryService);
            var fileTime = file?.Exists is true ? _fileSystem.GetLastWriteTimeUtc(file) : (DateTime?)null;

            bool hasChanged;
            if (IsFileOfItem && item.NfoTicks is { } ticks)
            {
                // Any other time counts: a file that was moved here or that is no longer hidden by its changed version may be older
                hasChanged = fileTime is not null && fileTime.Value.Ticks != ticks;
            }
            else
            {
                // 1 minute tolerance to avoid detecting our own file writes
                hasChanged = fileTime - item.DateLastSaved > TimeSpan.FromMinutes(1);
            }

            if (IsFileOfItem && !hasChanged)
            {
                item.NfoTicks = fileTime?.Ticks ?? 0;
            }

            return hasChanged;
        }

        private static IReadOnlyCollection<string> GetEmptyEntries(string path)
            => NfoUpdater.GetEmptyEntries(File.ReadAllText(path));

        protected abstract void Fetch(MetadataResult<T> result, string path, CancellationToken cancellationToken);

        protected abstract FileSystemMetadata? GetXmlFile(ItemInfo info, IDirectoryService directoryService);
    }
}
