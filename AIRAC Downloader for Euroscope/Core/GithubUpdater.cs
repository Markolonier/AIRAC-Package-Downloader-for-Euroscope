using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    internal class GithubUpdater
    {
        private static readonly string RepoUrl = "https://api.github.com/repos/Markolonier/AIRAC-Package-Downloader-for-Euroscope/releases/latest";

        private GithubRelease? CurrentRelease = null;

        public class GithubRelease
        {
            public string tag_name { get; set; }
            public List<Asset> assets { get; set; }

            public class Asset
            {
                public string browser_download_url { get; set; }
            }
            public string body { get; set; }
        }


        /// <summary>
        /// Retrieves the latest release metadata from the configured GitHub repository and
        /// deserializes it into a <see cref="GithubRelease"/> instance stored in <see cref="CurrentRelease"/>.
        /// </summary>
        /// <remarks>
        /// Behavior:
        /// - A new <see cref="HttpClient"/> is created for the request and the User-Agent header is set to "AppUpdater".
        /// - The method performs an HTTP GET against the GitHub releases API (<see cref="RepoUrl"/>).
        /// - On success the JSON payload is deserialized using <see cref="System.Text.Json.JsonSerializer"/>
        ///   into the internal <see cref="GithubRelease"/> type and assigned to <see cref="CurrentRelease"/>.
        /// - A debug representation of the deserialized release is written via <see cref="System.Diagnostics.Debug"/>.
        /// 
        /// Notes:
        /// - Network-related failures surface as <see cref="HttpRequestException"/> and are rethrown so callers can handle them.
        /// - Unexpected exceptions are rethrown to preserve current behavior; callers may consider wrapping this call
        ///   to provide user-friendly error handling.
        /// - If deserialization yields null (unexpected JSON), <see cref="CurrentRelease"/> will be null and callers should
        ///   handle that scenario.
        /// </remarks>
        /// <returns>The deserialized <see cref="GithubRelease"/> for the latest release (may be null if deserialization failed).</returns>
        /// <exception cref="HttpRequestException">Thrown when the HTTP request to the GitHub API fails.</exception>
        public async Task<GithubRelease> CheckUpdates()
        {
            // Create and prepare client
            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AppUpdater");

            var json = "";

            // Download json from Github API
            try
            {
                using var response = await client.GetAsync(RepoUrl);
                response.EnsureSuccessStatusCode();
                json = await response.Content.ReadAsStringAsync();

                // Create GithubRelease data
                CurrentRelease = JsonSerializer.Deserialize<GithubRelease>(json);
                Debug.WriteLine(JsonSerializer.Serialize<GithubRelease>(CurrentRelease));
            }
            catch (HttpRequestException ex)
            {
                Debug.WriteLine($"HTTP request failed: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                throw;
            }

            
            return CurrentRelease;
        }

        /// <summary>
        /// Downloads the preferred release asset from the currently loaded GitHub release and launches
        /// a PowerShell-based updater that replaces the current application files and restarts the app.
        /// </summary>
        /// <remarks>
        /// Behavior:
        /// - If <see cref="CurrentRelease"/> is not populated or contains no assets, <see cref="CheckUpdates"/> is called.
        /// - The method prefers a direct installer executable (*.exe). If none is found, it falls back to a ZIP (*.zip).
        /// - The chosen asset is downloaded into the user's "Downloads" folder.
        /// - A PowerShell command is constructed that:
        ///   * waits for the current process to exit,
        ///   * preserves any existing configuration files,
        ///   * either copies the downloaded EXE into the app folder or extracts the ZIP and copies its contents,
        ///   * restores saved configuration files,
        ///   * removes temporary files and restarts the application.
        /// - The PowerShell command is executed via a new cmd.exe / powershell process and the current process is terminated.
        /// 
        /// Notes on error handling:
        /// - Network errors during the download will surface as <see cref="HttpRequestException"/>.
        /// - This method assumes at least one suitable release asset (*.exe or *.zip) exists; if not, a runtime exception will occur
        ///   when attempting to access the selected asset's properties.
        /// </remarks>
        /// <exception cref="HttpRequestException">Thrown when the HTTP download of the asset fails.</exception>
        public async Task DownloadUpdate()
        {
            // Ensure we have release data with assets; otherwise fetch latest release info.
            if (CurrentRelease?.assets == null || CurrentRelease.assets.Count == 0) await CheckUpdates();

            // Select preferred asset: prefer .exe, otherwise use .zip
            var asset = CurrentRelease.assets.FirstOrDefault(a => a.browser_download_url.EndsWith(".exe"));
            if (asset == null) asset = CurrentRelease.assets.FirstOrDefault(a => a.browser_download_url.EndsWith(".zip"));
            if (asset == null) throw new InvalidOperationException("No suitable release asset (.exe or .zip) found.");

            string DownloadUrl = asset.browser_download_url;

            // Determine download destination: user's Downloads folder
            string DownloadsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

            // Construct the full path for the downloaded file (use the last segment of the asset URL as filename)
            string zipPath = Path.Combine(DownloadsFolder, DownloadUrl.Split('/').Last());


            // Download the selected asset to disk
            try
            {
                using var client = new HttpClient();
                using var response = await client.GetAsync(asset.browser_download_url);
                response.EnsureSuccessStatusCode();
                var data = await response.Content.ReadAsByteArrayAsync();
                await File.WriteAllBytesAsync(zipPath, data);
            }
            catch (HttpRequestException ex)
            {
                // Log network-related errors and rethrow so callers can handle them.
                Debug.WriteLine($"HTTP request failed: {ex.Message}");
                throw;
            }
            catch (Exception ex)
            {
                // Propagate unexpected exceptions (keeps current behavior).
                Debug.WriteLine($"Unexpected error occurred: {ex.Message}");
                throw;
            }
            string appDir = AppContext.BaseDirectory;
            string extractDir = Path.Combine(DownloadsFolder, "_temp AIRAC Download updater");
            string procName = Process.GetCurrentProcess().ProcessName;

            // Construct a PowerShell command that:
            // - waits for the current process to exit,
            // - preserves configuration files,
            // - deletes all other files from the app folder,
            // - copies a downloaded EXE directly or extracts a ZIP and copies its contents,
            // - restores configuration files,
            // - removes temporary files and restarts the application.
            //
            // Note: The command is built as a single string and executed via cmd.exe -> powershell.
            // The command intentionally uses -NoProfile and -ExecutionPolicy Bypass to reduce side effects.
            string psCommand =
                "$ErrorActionPreference = 'Continue'; " +
                $"$file = '{zipPath}'; " +
                $"$dest = '{extractDir}'; " +
                $"$app = '{appDir}'; " +
                $"$procName = '{procName}'; " +
                "$exe = Join-Path $app 'AIRAC Downloader for Euroscope.exe'; " +
                "while (Get-Process -Name '$procName' -ErrorAction SilentlyContinue) { Start-Sleep -Milliseconds 200 }; " +

            // SAVE CONFIG FILES (IF EXIST)
            "$config1 = Get-ChildItem -Path $app -Filter '*.config' -File -ErrorAction SilentlyContinue; " +
                "$config2 = Get-ChildItem -Path $app -Filter 'AIRAC Downloader Configuration.json' -File -ErrorAction SilentlyContinue; " +
                "$backup = @(); if ($config1) { $backup += $config1 }; if ($config2) { $backup += $config2 }; " +
                "$backupPaths = $backup.FullName; " +

                // DELETE ALL FILES EXCEPT CONFIGS
                "Get-ChildItem -Path $app | Where-Object { $backupPaths -notcontains $_.FullName } | Remove-Item -Recurse -Force; " +

                // CASE 1: EXE (DIRECT DOWNLOAD)
                "if ($file.ToLower().EndsWith('.exe')) { " +

                    // COPY EXE TO APP FOLDER
                    "$targetExe = Join-Path $app (Split-Path $file -Leaf); " +
                    "Copy-Item -Path $file -Destination $targetExe -Force; " +

                "} " +

                // CASE 2: ZIP (NEEDS EXTRACTION)
                "else {" +
                    "if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }; " +
                    "Expand-Archive -Path $file -DestinationPath $dest -Force; " +

                    // CHECK FOR SUBFOLDER (SOMETIMES ZIP CONTAINS A SINGLE FOLDER WITH ALL FILES IN IT, SOMETIMES NOT)
                    "$sub = Get-ChildItem -Path $dest -Directory | Select-Object -First 1; " +
                    "if ($sub) { $source = $sub.FullName } else { $source = $dest }; " +

                    // COPY FILES TO APP FOLDER
                    "Copy-Item -Path ($source + '\\*') -Destination $app -Recurse -Force; " +
                "}" +

                // RESTORE CONFIGS
                "foreach ($c in $backup) { Copy-Item -Path $c.FullName -Destination $app -Force }; " +

                // DELETE ZIP + TEMP FOLDER (IGNORE ERRORS)
                "Start-Sleep -Milliseconds 300; " +
                "try { Remove-Item $file -Force -ErrorAction Stop } catch {}; " +
                "try { Remove-Item $dest -Recurse -Force -ErrorAction Stop } catch {}; " +

                // START APP
                "Start-Process $exe; ";



            // Execute the PowerShell command via cmd.exe. We run cmd to call PowerShell because some environments
            // may have PowerShell configured differently; this keeps the invocation explicit.
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/C powershell -NoProfile -ExecutionPolicy Bypass -Command \"{psCommand}\"",
                CreateNoWindow = false,
                UseShellExecute = false,
            });

            // Terminate current process so the updater script can replace files without locking issues.
            Process.GetCurrentProcess().Kill();
        }
    }
}
