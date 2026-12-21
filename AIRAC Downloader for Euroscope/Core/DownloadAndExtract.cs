using SharpCompress.Archives;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    /// <summary>
    /// Opens the package download page, waits for a completed archive in the
    /// download folder, then extracts it into the target package folder.
    /// </summary>
    internal class DownloadAndExtract
    {

        private const string DefaultBaseUrl = "https://files.aero-nav.com/";
        private const int DefaultTimeoutMinutes = 10;


        private readonly string _icao;

        // The folder where we expect the download from the browser
        private readonly string _downloadFolder;

        // The folder where the package get's extracted to
        private readonly string _targetFolder;

        // Full path to the package folder, formed from the target folder and ICAO.
        private readonly string _firFolder;
        private readonly string _baseUrl;

        private static TimeSpan _downloadTimeout = TimeSpan.FromMinutes(10);

        /// <summary>
        /// Gets or sets how long to wait for the archive download to complete.
        /// Setting a null or non-positive value restores the default timeout.
        /// </summary>
        public static TimeSpan? DownloadTimeout
        {
            get => _downloadTimeout;
            set 
            {
                if (value is not null &&
                    value > TimeSpan.Zero)
                {
                    _downloadTimeout = (TimeSpan)value;
                }
                else
                {
                    _downloadTimeout = TimeSpan.FromMinutes(DefaultTimeoutMinutes);
                }
            }
        }

        /// <summary>
        /// Creates a downloader for the specified package and folders.
        /// </summary>
        /// <param name="ICAO">Package identifier used in the download URL and folder name.</param>
        /// <param name="targetFolder">Parent folder where the package will be extracted.</param>
        /// <param name="DownloadFolder">Folder to monitor for the downloaded archive.</param>
        /// <param name="BaseUrl">Optional base URL for the package download page.</param>
        public DownloadAndExtract(
            string ICAO,
            string targetFolder,
            string? DownloadFolder = null,
            string? BaseUrl = null)
        {
            _icao = ICAO;
            _targetFolder = Path.GetFullPath(targetFolder);
            _downloadFolder = Path.GetFullPath(DownloadFolder ?? GetDefaultDownloadFolder());
            _baseUrl = BaseUrl ?? DefaultBaseUrl;
            _firFolder = Path.Combine(_targetFolder, _icao);
        }

        /// <summary>
        /// Uses the current user's Downloads folder when no download folder is supplied.
        /// </summary>
        private static string GetDefaultDownloadFolder() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        /// <summary>
        /// Opens the download page, waits for a matching archive to finish downloading,
        /// and then extracts it.
        /// </summary>
        /// <param name="cancellationToken">Token that can cancel the wait for the download.</param>
        public async Task ScanAndExtract(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Directory.CreateDirectory(_downloadFolder);

            // Monitor only compatible archives whose names start with this package's ICAO.
            var fileWatcher = new CustomFileSystemWatcher(
                _downloadFolder,
                name => name.StartsWith(
                        _icao,
                        StringComparison.OrdinalIgnoreCase) &&
                    (name.EndsWith(
                        ".zip",
                        StringComparison.OrdinalIgnoreCase) ||
                    name.EndsWith(
                        ".7z",
                        StringComparison.OrdinalIgnoreCase)));

            // Completes when the watcher reports that a matching archive is ready.
            var downloadCompleted = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

            void OnFileDownloadComplete(string file)
            {
                // Store the full path so extraction does not depend on the current directory.
                downloadCompleted.TrySetResult(Path.GetFullPath(file));
            }

            fileWatcher.FileDownloadComplete += OnFileDownloadComplete;

            // Link watcher cancellation to the caller's token so either can stop monitoring.
            using var watcherCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            // Start polling before opening the browser so the download event cannot be missed.
            Task watching = fileWatcher.StartAsync(watcherCts.Token);
            string zipFile;

            try
            {
                OpenBrowser();

                // Race the download event and watcher task against the configured timeout.
                Task timeoutTask = Task.Delay(
                    _downloadTimeout,
                    cancellationToken);

                Task completedTask = await Task.WhenAny(
                    downloadCompleted.Task,
                    watching,
                    timeoutTask);

                if (completedTask == downloadCompleted.Task)
                {
                    zipFile = await downloadCompleted.Task;
                }
                else if (completedTask == watching)
                {
                    // Awaiting propagates any exception raised by the watcher.
                    await watching;
                    throw new InvalidOperationException("The downloaded watcher stopped before the download completed.");
                }
                else
                {
                    // Distinguish cancellation from an actual timeout.
                    cancellationToken.ThrowIfCancellationRequested();
                    throw new TimeoutException($"The download for {_icao} was not completed within {_downloadTimeout.TotalMinutes:0.#} minutes.");
                }
            }
            finally
            {
                // Stop monitoring and detach the handler regardless of how the wait ended.
                watcherCts.Cancel();
                fileWatcher.FileDownloadComplete -= OnFileDownloadComplete;

                try
                {
                    await watching;
                }
                catch (OperationCanceledException) when (watcherCts.IsCancellationRequested)
                {
                    // Expected when stopping the watcher.
                }
            }

            Extraction(zipFile);
        }


        /// <summary>
        /// Extracts the archive to a temporary folder, then replaces the existing
        /// package folder only after extraction succeeds.
        /// </summary>
        /// <param name="zipFile">Full path to the completed ZIP or 7z archive.</param>
        private void Extraction(string zipFile)
        {
            // Ensure base folder exists
            Directory.CreateDirectory(_targetFolder);

            // Use unique temporary names to avoid collisions with previous or concurrent runs.
            string stagingFolder = Path.Combine(_targetFolder, $".{_icao}.extract-{Guid.NewGuid():N}");
            string backupFolder = Path.Combine(_targetFolder, $".{_icao}.backup-{Guid.NewGuid():N}");

            Directory.CreateDirectory(stagingFolder);

            try
            {
                // Extract into staging first, leaving the current package untouched if this fails.
                switch (Path.GetExtension(zipFile))
                {
                    case string extension when extension.Equals(".zip", StringComparison.OrdinalIgnoreCase):
                        ZipFile.ExtractToDirectory(
                            zipFile,
                            stagingFolder,
                            overwriteFiles: true);
                        break;

                    case string extension when extension.Equals(".7z", StringComparison.OrdinalIgnoreCase):
                        using (var archive = ArchiveFactory.OpenArchive(zipFile))
                        {
                            foreach (var entry in archive.Entries)
                            {
                                entry.WriteToDirectory(
                                    stagingFolder,
                                    new SharpCompress.Common.ExtractionOptions
                                    {
                                        ExtractFullPath = true,
                                        Overwrite = true
                                    });
                            }
                        }
                        break;

                    default:
                        throw new NotSupportedException(
                            $"The archive format is not supported: {zipFile}");
                }

                bool backedUp = false;

                // Move the existing package aside so it can be restored if installation fails.
                if (Directory.Exists(_firFolder))
                {
                    Directory.Move(_firFolder, backupFolder);
                    backedUp = true;
                }

                try
                {
                    // Directory.Move keeps the final installation on the same volume.
                    Directory.Move(stagingFolder, _firFolder);
                }
                catch (Exception installException)
                {
                    // Restore the previous package if the new folder could not be installed.
                    if (backedUp && !Directory.Exists(_firFolder))
                    {
                        try
                        {
                            Directory.Move(backupFolder, _firFolder);
                        }
                        catch(Exception restoreException)
                        {
                            throw new AggregateException(
                                $"Could not install new package or restore previous one.\nPackageFolder: {_firFolder}\nBackupFolder: {backupFolder}\nTemporary Extraction Folder: {stagingFolder}",
                                installException,
                                restoreException);
                        }
                    }

                    throw;
                }

                // The new package is installed, so the previous copy is no longer needed.
                if (backedUp)
                {
                    Directory.Delete(backupFolder, recursive: true);
                }

                // Remove the downloaded archive after successful installation.
                File.Delete(zipFile);
            }
            catch
            {
                // Clean up any staging files left behind by a failed extraction or install.
                if (Directory.Exists(stagingFolder))
                {
                    Directory.Delete(stagingFolder, recursive: true);
                }
                throw;
            }
        }


        /// <summary>
        /// Opens the package page in the user's default browser.
        /// </summary>
        private void OpenBrowser()
        {
            string url = _baseUrl + _icao;
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }
}
