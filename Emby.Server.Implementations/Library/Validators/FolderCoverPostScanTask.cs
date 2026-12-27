using System;
using System.Threading;
using System.Threading.Tasks;
using Jellyfin.Data.Enums;
using MediaBrowser.Controller.Drawing;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Library;
using MediaBrowser.Providers.Folders;
using Microsoft.Extensions.Logging;

namespace Emby.Server.Implementations.Library.Validators;

/// <summary>
/// Updates the generated covers of folders. A scan refreshes a folder before its contents,
/// so the covers of new titles are only there once it is done.
/// </summary>
public class FolderCoverPostScanTask : ILibraryPostScanTask
{
    private readonly ILibraryManager _libraryManager;
    private readonly IImageProcessor _imageProcessor;
    private readonly ILogger<FolderCoverPostScanTask> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="FolderCoverPostScanTask" /> class.
    /// </summary>
    /// <param name="libraryManager">The library manager.</param>
    /// <param name="imageProcessor">The image processor.</param>
    /// <param name="logger">The logger.</param>
    public FolderCoverPostScanTask(
        ILibraryManager libraryManager,
        IImageProcessor imageProcessor,
        ILogger<FolderCoverPostScanTask> logger)
    {
        _libraryManager = libraryManager;
        _imageProcessor = imageProcessor;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool RunAfterLibraryRefresh => true;

    /// <inheritdoc />
    public async Task Run(IProgress<double> progress, CancellationToken cancellationToken)
    {
        var folders = _libraryManager.GetItemList(new InternalItemsQuery
        {
            IncludeItemTypes = [BaseItemKind.Folder],
            Recursive = true
        });

        for (var i = 0; i < folders.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await FolderCover.UpdateAsync(_libraryManager, _imageProcessor, folders[i], cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating the cover of folder {Path}", folders[i].Path);
            }

            progress.Report(100d * (i + 1) / folders.Count);
        }

        progress.Report(100);
    }
}
