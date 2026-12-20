using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    /// <summary>
    /// Identifies which GitHub release channel the updater should check.
    /// </summary>
    internal enum ReleaseChannel
    {
        Stable,
        PreRelease
    }

    /// <summary>
    /// Checks GitHub for newer releases and downloads and installs the selected update.
    /// </summary>
    internal sealed class GithubUpdater
    {
        // GitHub's releases endpoint returns releases from both channels.
        private const string ReleasesUrl =
            "https://api.github.com/repos/Markolonier/AIRAC-Package-Downloader-for-Euroscope/releases";

        // Reuse one client for API requests and asset downloads.
        private static readonly HttpClient Client = CreateHttpClient();

        /// <summary>
        /// Creates the shared HTTP client and sets the User-Agent required by GitHub.
        /// </summary>
        private static HttpClient CreateHttpClient()
        {
            var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("AIRAC-Package-Downloader");
            return client;
        }

        /// <summary>
        /// Represents the release data returned by GitHub's API.
        /// </summary>
        internal sealed class GithubRelease
        {
            // The release tag, usually formatted as a version such as "v3.0.0".
            [JsonPropertyName("tag_name")]
            public string TagName { get; set; } = "";

            // True when GitHub marks this release as a prerelease.
            [JsonPropertyName("prerelease")]
            public bool IsPrerelease { get; set; }

            // Downloadable files attached to the release.
            [JsonPropertyName("assets")]
            public List<Asset> Assets { get; set; } = [];

            // Release notes shown to the user.
            [JsonPropertyName("body")]
            public string? Body { get; set; }

            /// <summary>
            /// Represents a downloadable file attached to a GitHub release.
            /// </summary>
            internal sealed class Asset
            {
                [JsonPropertyName("browser_download_url")]
                public string DownloadUrl { get; set; } = "";
            }
        }

        /// <summary>
        /// Finds the newest release in the requested channel that is newer than the installed version.
        /// </summary>
        /// <param name="currentVersion">The installed version, for example "v3.0.0".</param>
        /// <param name="channel">Whether to check stable releases or prereleases.</param>
        /// <returns>The newest matching update, or null if no newer version is available.</returns>
        public async Task<GithubRelease?> CheckUpdates(
            string currentVersion,
            ReleaseChannel channel)
        {
            // Parse the installed version first so invalid version strings fail clearly.
            var installed = SemanticVersion.Parse(currentVersion);

            // Fetch all releases; channel filtering is performed locally below.
            using var response = await Client.GetAsync(ReleasesUrl);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();
            var releases = JsonSerializer.Deserialize<List<GithubRelease>>(json)
                ?? throw new InvalidDataException("GitHub did not return a valid release list.");

            // Keep only the selected channel, discard tags that are not valid semantic
            // versions, and exclude equal or older versions to prevent downgrade prompts.
            var candidates = releases
                .Where(release => channel == ReleaseChannel.PreRelease || !release.IsPrerelease)
                .Select(release => (Release: release, Parsed: SemanticVersion.TryParse(release.TagName)))
                .Where(item => item.Parsed is not null)
                .Where(item => item.Parsed!.CompareTo(installed) > 0)
                .OrderByDescending(item => item.Parsed)
                .ToList();

            // If there are no candidates, the default tuple contains a null Release.
            return candidates.FirstOrDefault().Release;
        }

        /// <summary>
        /// Downloads a release asset and starts a separate process to replace the application files.
        /// </summary>
        /// <param name="release">The release selected by <see cref="CheckUpdates"/>.</param>
        public async Task DownloadUpdate(GithubRelease release)
        {
            // Prefer the first valid EXE or ZIP asset attached to the release.
            var asset = release.Assets.FirstOrDefault(a =>
                Uri.TryCreate(a.DownloadUrl, UriKind.Absolute, out var uri) &&
                (uri.AbsolutePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                 uri.AbsolutePath.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)))
                ?? throw new InvalidOperationException("The release has no suitable EXE- or ZIP-file.");

            // Save the asset in the user's Downloads folder, using its URL filename.
            var uri = new Uri(asset.DownloadUrl);
            var filePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads",
                Path.GetFileName(uri.LocalPath));

            Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

            // Stream the download to disk instead of holding the entire asset in memory.
            using (var response = await Client.GetAsync(
                asset.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                await using var source = await response.Content.ReadAsStreamAsync();
                await using var destination = File.Create(filePath);
                await source.CopyToAsync(destination);
            }

            // Capture the running executable and process ID so the updater can restart
            // the same application after replacing its files.
            var appExe = Process.GetCurrentProcess().MainModule?.FileName
                ?? throw new InvalidOperationException("The path of this software could not be established");
            var appDir = Path.GetDirectoryName(appExe)!;
            var tempDir = Path.Combine(Path.GetDirectoryName(filePath)!, "_AIRAC_Update");
            var backupDir = Path.Combine(tempDir, "config");
            var processId = Environment.ProcessId;

            // Build a PowerShell script that waits for this process to exit, backs up
            // configuration, replaces application files, restores configuration, and restarts the app.
            var script = $@"
$ErrorActionPreference = 'Stop'
$file = {PsQuote(filePath)}
$app = {PsQuote(appDir)}
$appExe = {PsQuote(appExe)}
$temp = {PsQuote(tempDir)}
$backup = {PsQuote(backupDir)}
$processId = {processId}

# Wait until the current application has exited before replacing its files.
while (Get-Process -Id $processId -ErrorAction SilentlyContinue) {{
    Start-Sleep -Milliseconds 200
}}

# Create a clean temporary directory for configuration backups and ZIP extraction.
if (Test-Path -LiteralPath $temp) {{
    Remove-Item -LiteralPath $temp -Recurse -Force
}}
New-Item -ItemType Directory -Path $backup -Force | Out-Null

# Preserve .config files and the application's JSON configuration, if present.
Get-ChildItem -LiteralPath $app -File -Filter '*.config' |
    Copy-Item -Destination $backup -Force
$jsonConfig = Join-Path $app 'AIRAC Downloader Configuration.json'
if (Test-Path -LiteralPath $jsonConfig) {{
    Copy-Item -LiteralPath $jsonConfig -Destination $backup -Force
}}

# Remove the old installation files before copying the update.
Get-ChildItem -LiteralPath $app -Force |
    Remove-Item -Recurse -Force

# An EXE asset replaces the running application executable directly.
# A ZIP asset is extracted; if it contains one top-level directory, copy that directory's contents.
if ($file.EndsWith('.exe', [StringComparison]::OrdinalIgnoreCase)) {{
    Copy-Item -LiteralPath $file -Destination $appExe -Force
}} else {{
    $extract = Join-Path $temp 'extract'
    Expand-Archive -LiteralPath $file -DestinationPath $extract -Force
    $items = @(Get-ChildItem -LiteralPath $extract -Force)
    if ($items.Count -eq 1 -and $items[0].PSIsContainer) {{
        $source = $items[0].FullName
    }} else {{
        $source = $extract
    }}
    Get-ChildItem -LiteralPath $source -Force |
        Copy-Item -Destination $app -Recurse -Force
}}

# Restore saved configuration after the new application files are in place.
Get-ChildItem -LiteralPath $backup -Force |
    Copy-Item -Destination $app -Force

# Remove downloaded and temporary files, then restart the updated application.
Remove-Item -LiteralPath $file -Force
Remove-Item -LiteralPath $temp -Recurse -Force
Start-Process -FilePath $appExe
";

            // Encode the script as UTF-16LE for PowerShell's -EncodedCommand argument.
            // This avoids quoting problems when paths contain spaces or special characters.
            var encodedScript = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Use ArgumentList so each PowerShell option is passed as a distinct argument.
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-ExecutionPolicy");
            startInfo.ArgumentList.Add("Bypass");
            startInfo.ArgumentList.Add("-EncodedCommand");
            startInfo.ArgumentList.Add(encodedScript);

            // Start the updater before exiting, so it can wait for this process to release its files.
            if (Process.Start(startInfo) is null)
            {
                throw new InvalidOperationException("The update process could not be startet");
            }

            Environment.Exit(0);
        }

        /// <summary>
        /// Escapes a string for use as a single-quoted PowerShell string literal.
        /// </summary>
        private static string PsQuote(string value) =>
            "'" + value.Replace("'", "''") + "'";

        /// <summary>
        /// Parses and compares semantic versions, including prerelease identifiers.
        /// </summary>
        private sealed record SemanticVersion(
            int Major, int Minor, int Patch, string? Prerelease)
            : IComparable<SemanticVersion>
        {
            /// <summary>
            /// Parses a version or throws if the input is invalid.
            /// </summary>
            public static SemanticVersion Parse(string value) =>
                TryParse(value) ??
                throw new ArgumentException($"Invalid Version Number: {value}", nameof(value));

            /// <summary>
            /// Parses a semantic version tag. Returns null when the tag is invalid.
            /// Supports an optional "v" prefix, prerelease suffix, and build metadata.
            /// </summary>
            public static SemanticVersion? TryParse(string value)
            {
                var tag = value.Trim();

                // GitHub tags commonly use a leading "v", which is not part of the version.
                if (tag.StartsWith('v') || tag.StartsWith('V'))
                    tag = tag[1..];

                // Build metadata does not affect semantic version precedence.
                var plus = tag.IndexOf('+');
                if (plus >= 0)
                    tag = tag[..plus];

                // Separate the numeric version components from any prerelease suffix.
                var dash = tag.IndexOf('-');
                var prerelease = dash >= 0 ? tag[(dash + 1)..] : null;
                var core = dash >= 0 ? tag[..dash] : tag;
                var parts = core.Split('.');

                // This updater expects exactly three numeric components: major.minor.patch.
                if (parts.Length != 3 ||
                    !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var major) ||
                    !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var minor) ||
                    !int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var patch) ||
                    (dash >= 0 && string.IsNullOrWhiteSpace(prerelease)))
                    return null;

                return new SemanticVersion(major, minor, patch, prerelease);
            }

            /// <summary>
            /// Compares versions by major, minor, patch, then prerelease precedence.
            /// A stable version ranks higher than a prerelease with the same numeric version.
            /// </summary>
            public int CompareTo(SemanticVersion? other)
            {
                if (other is null) return 1;

                var result = Major.CompareTo(other.Major);
                if (result == 0) result = Minor.CompareTo(other.Minor);
                if (result == 0) result = Patch.CompareTo(other.Patch);
                if (result != 0) return result;

                // For the same major.minor.patch, the stable version is newer.
                if (Prerelease is null) return other.Prerelease is null ? 0 : 1;
                if (other.Prerelease is null) return -1;

                // Compare prerelease identifiers from left to right, following SemVer:
                // numeric identifiers sort before non-numeric identifiers.
                var left = Prerelease.Split('.');
                var right = other.Prerelease.Split('.');
                for (var i = 0; i < Math.Min(left.Length, right.Length); i++)
                {
                    var leftNumeric = long.TryParse(left[i], NumberStyles.None, CultureInfo.InvariantCulture, out var leftNumber);
                    var rightNumeric = long.TryParse(right[i], NumberStyles.None, CultureInfo.InvariantCulture, out var rightNumber);

                    result = leftNumeric && rightNumeric
                        ? leftNumber.CompareTo(rightNumber)
                        : leftNumeric != rightNumeric
                            ? (leftNumeric ? -1 : 1)
                            : string.Compare(left[i], right[i], StringComparison.Ordinal);

                    if (result != 0) return result;
                }

                // If all shared identifiers match, the version with fewer identifiers sorts first.
                return left.Length.CompareTo(right.Length);
            }
        }
    }
}