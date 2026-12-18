using System.IO;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    /// <summary>
    /// Polls a directory and raises events when files are created, changed, or deleted.
    /// </summary>
    internal sealed class CustomFileSystemWatcher
    {
        private const int DefaultPollingInterval = 500;

        private sealed record FileState(
            DateTime LastWriteUtc,
            long Length,
            int StableScans,
            bool CompletionRaised);
        private readonly string FolderPath;

        private readonly Func<string, bool> _fileNameFilter;

        // Stores each file's FileState to detect changes.
        private readonly Dictionary<string, FileState> _files = new(StringComparer.OrdinalIgnoreCase);
        
        // Prevents multiple polling loops from running at the same time.
        private int _isRunning;

        private static int _pollingInterval = 500;

        public static int? PollingInterval {
            get => _pollingInterval;
            set
            {
                if ((value is not null) &&
                    (value > 0))
                {
                    _pollingInterval = (int)value;
                }
                else
                {
                    _pollingInterval = DefaultPollingInterval;
                }
            }
        }

        /// <summary>Raised when an existing file's timestamp or size changes.</summary>
        public event Action<string>? FileChanged;

        /// <summary>Raised when a file appears in the directory.</summary>
        public event Action<string>? FileCreated;

        /// <summary>Raised when a previously tracked file disappears.</summary>
        public event Action<string>? FileDeleted;

        ///<summary>Raised when a file with the Filter has been finished downloading</summary>
        public event Action<string>? FileDownloadComplete;

        /// <summary>
        /// Creates a watcher for an existing directory and records its current files.
        /// Existing files are treated as the initial state and do not raise events.
        /// </summary>
        public CustomFileSystemWatcher(
            string path,
            Func<string, bool>? fileNameFilter = null)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);
            FolderPath = Path.GetFullPath(path);

            if (!Directory.Exists(FolderPath))
                throw new DirectoryNotFoundException($"WatchFolder not found: {FolderPath}");

            _fileNameFilter = fileNameFilter ?? (_ => true);

            foreach (var file in Directory.GetFiles(FolderPath))
            {
                if (!_fileNameFilter(Path.GetFileName(file)))
                    continue;
                if (TryGetSnapshot(file, out var snapshot))
                {
                    _files[file] = new FileState(snapshot.LastWriteUtc, snapshot.Length, 0, true);
                }
            }
        }

        /// <summary>
        /// Starts polling until the supplied cancellation token is cancelled.
        /// </summary>
        public async Task StartAsync(CancellationToken cancellationToken)
        {
            if (Interlocked.Exchange(ref _isRunning, 1) != 0) throw new InvalidOperationException("The Watcher is already running");
            try
            {
                while (true)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    CheckFiles();

                    // Yield between scans rather than blocking the calling thread.
                    await Task.Delay(_pollingInterval, cancellationToken).ConfigureAwait(false);
                }
            }
            finally
            {
                // Allow the watcher to be started again after it stops or fails.
                Volatile.Write(ref _isRunning, 0);
            }
        }

        /// <summary>
        /// Compares the current directory contents with the previously recorded state.
        /// </summary>
        private void CheckFiles()
        {
            var currentFiles = Directory.GetFiles(FolderPath)
                .Where(file => _fileNameFilter(Path.GetFileName(file)))
                .ToArray();

            var present = new HashSet<string>(currentFiles, StringComparer.OrdinalIgnoreCase);

            foreach (var file in currentFiles)
            {
                // The file may disappear between listing the directory and reading its metadata.
                if (!TryGetSnapshot(file, out var snapshot))
                    continue;

                if (!_files.TryGetValue(file, out var state))
                {
                    state = new FileState(snapshot.LastWriteUtc, snapshot.Length, 1, false);
                    _files[file] = state;
                    FileCreated?.Invoke(file);
                    continue;
                }

                if (state.LastWriteUtc != snapshot.LastWriteUtc || state.Length != snapshot.Length)
                {
                    state = new FileState(snapshot.LastWriteUtc, snapshot.Length, 1, false);
                    _files[file] = state;
                    FileChanged?.Invoke(file);
                    continue;
                }

                state = state with { StableScans = state.StableScans + 1 };
                _files[file] = state;

                if(!state.CompletionRaised &&
                    state.StableScans >= 3 &&
                    IsExclusivelyReadable(file) &&
                    !HasTemporaryDownloadFile(file))
                {
                    _files[file] = state with { CompletionRaised = true };
                    FileDownloadComplete?.Invoke(file);
                }
            }

            // Use a copy because entries are removed from the dictionary in this loop.
            foreach (var deleted in _files.Keys.Where(file => !present.Contains(file)).ToArray())
            {
                _files.Remove(deleted);
                FileDeleted?.Invoke(deleted);
            }
            
        }

        private static bool IsExclusivelyReadable(string path)
        {
            try
            {
                using var stream = new FileStream(
                    path, FileMode.Open, FileAccess.Read, FileShare.None);

                return stream.Length > 0;
            }
            catch (IOException)
            {
                return false;
            }
        }

        private static bool HasTemporaryDownloadFile(string zipPath) =>
            File.Exists(zipPath + ".part") ||
            File.Exists(zipPath + ".crdownload") ||
            File.Exists(zipPath + ".tmp");

        /// <summary>
        /// Reads a file's metadata as a snapshot, returning false if the file no longer exists.
        /// </summary>
        private static bool TryGetSnapshot(
        string path,
        out (DateTime LastWriteUtc, long Length) snapshot)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                {
                    snapshot = default;
                    return false;
                }

                snapshot = (info.LastWriteTimeUtc, info.Length);
                return true;
            }
            catch (FileNotFoundException)
            {
                // The file may have been deleted after it was discovered.
                snapshot = default;
                return false;
            }
        }
    }
}
