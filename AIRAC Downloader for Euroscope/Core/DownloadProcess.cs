using System;
using System.Buffers.Text;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Policy;
using System.Text;
using System.Windows;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    internal class DownloadProcess
    {
        private TaskCompletionSource<bool> _watcher = new();
        private FileSystemWatcher? watcher;

        private readonly string BaseUrl = "https://files.aero-nav.com/";

        private readonly string ICAO;
        private readonly string DownloadFolder;
        private readonly string TargetFolder;
        private string ExtractedDir;
        public bool doScanning = true;
        private int downloadTimeoutMills;

        public DownloadProcess(string ICAO, string targetFolder, string? DownloadFolder = null, string? BaseUrl = null, int downloadTimeoutMinutes = 10)
        {
            this.ICAO = ICAO;
            this.TargetFolder = targetFolder;
            this.downloadTimeoutMills = downloadTimeoutMinutes * 60000;

            if (DownloadFolder != null) this.DownloadFolder = DownloadFolder;
            else this.DownloadFolder = GetDefaultDownloadFolder();

            if(BaseUrl != null) this.BaseUrl = BaseUrl;

            
        }

        public async Task<bool> ScanAndExtractAndInject()
        {
            OpenBrowser();
            string? zipFileName = ZipFileAvailable();
            if (zipFileName == null)
            {
                throw new Exception($"No zip file for {ICAO} was found in {DownloadFolder} within the timeout.");
                return false;
            }
            bool extracted = Extraction();
            

            //tbd injection calling

            return true;
        }


        private static string GetDefaultDownloadFolder() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");

        private void OpenBrowser()
        {
            string url = BaseUrl + ICAO;
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        private string? ZipFileAvailable()
        {
            Stopwatch timeout = new Stopwatch();
            timeout.Start();
            while (doScanning && timeout.ElapsedMilliseconds < downloadTimeoutMills)
            {
                Task.Delay(1000).Wait();
                var subfiles = Directory.GetFiles(DownloadFolder, "*.zip");
                foreach (var file in subfiles)
                {
                    string fileName = Path.GetFileName(file);
                    if (!fileName.StartsWith(ICAO, StringComparison.OrdinalIgnoreCase)) continue;

                    // Wait until file is fully available
                    bool ok = WaitForFileAvailable(Path.GetFullPath(file), TimeSpan.FromMinutes(10));
                    if (!ok)
                    {
                        throw new Exception($"The file {fileName} could not be opened.");
                    }
                    return fileName;
                }
            }
            return null;
        }

        private bool Extraction()
        {
            try
            {
                // Ensure base folder exists
                Directory.CreateDirectory(TargetFolder);
                // Create a folder per FIR (overwrite behavior handled by ExtractToDirectory)
                this.ExtractedDir = Path.Combine(TargetFolder, ICAO);
                if (Directory.Exists(this.ExtractedDir))
                {
                    try
                    {
                        Directory.Delete(this.ExtractedDir, true);
                    }
                    catch (UnauthorizedAccessException ex)
                    {
                        Task.Delay(1000).Wait();
                        Directory.Delete(this.ExtractedDir, true);
                    }
                    catch (Exception ex)
                    {
                        throw ex;
                    }
                }
                Directory.CreateDirectory(this.ExtractedDir);
                Debug.WriteLine("Dir Created");
                // Extract (overwrite)
                try
                {
                    ZipFile.ExtractToDirectory(Path.Combine(DownloadFolder, ZipFileAvailable()), this.ExtractedDir, overwriteFiles: true);
                    Debug.WriteLine("Extracted");
                    File.Delete(Path.Combine(DownloadFolder, ZipFileAvailable()));
                    Debug.WriteLine("Zip Deleted");
                }
                catch (IOException)
                {
                    // In rare cases the zip may still be locked; retry once after small wait
                    Task.Delay(500).Wait();
                    ZipFile.ExtractToDirectory(Path.Combine(DownloadFolder, ZipFileAvailable()), this.ExtractedDir, overwriteFiles: true);
                    Debug.WriteLine("Zip Deleted 2nd try");
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            return true;   
        }
        public Task StartWatcher()
        {
            watcher = new FileSystemWatcher(this.DownloadFolder, "*.zip")
            {
                EnableRaisingEvents = true,
                IncludeSubdirectories = false
            };

            watcher.Changed += async (s, e) =>
            {
                try
                {
                    string fileName = Path.GetFileName(e.FullPath);
                    if (!fileName.StartsWith(ICAO, StringComparison.OrdinalIgnoreCase)) return;

                    // small delay to allow browser to create temp files (.crdownload etc.)
                    await Task.Delay(500);

                    // Wait until file is fully available
                    bool ok = WaitForFileAvailable(e.FullPath, TimeSpan.FromMinutes(10));
                    if (!ok)
                    {
                        throw new Exception($"The file {fileName} could not be opened.");
                    }
                    Debug.WriteLine("File Available");
                    // Ensure base folder exists
                    Directory.CreateDirectory(TargetFolder);

                    // Create a folder per FIR (overwrite behavior handled by ExtractToDirectory)
                    this.ExtractedDir = Path.Combine(TargetFolder, ICAO);
                    if (Directory.Exists(this.ExtractedDir))
                    {
                        try
                        {
                            Directory.Delete(this.ExtractedDir, true);
                        }
                        catch (UnauthorizedAccessException ex)
                        {
                            await Task.Delay(1000);
                            Directory.Delete(this.ExtractedDir, true);
                        }
                        catch (Exception ex)
                        {
                            throw ex;
                        }
                    }

                    Directory.CreateDirectory(this.ExtractedDir);
                    Debug.WriteLine("Dir Created");
                    // Extract (overwrite)
                    try
                    {
                        ZipFile.ExtractToDirectory(e.FullPath, this.ExtractedDir, overwriteFiles: true);
                        Debug.WriteLine("Extracted");
                        File.Delete(e.FullPath);
                        Debug.WriteLine("Zip Deleted");
                    }
                    catch (IOException)
                    {
                        // In rare cases the zip may still be locked; retry once after small wait
                        await Task.Delay(500);
                        ZipFile.ExtractToDirectory(e.FullPath, this.ExtractedDir, overwriteFiles: true);
                        Debug.WriteLine("Zip Deleted 2nd try");
                    }

                    // Stop watching
                    watcher.EnableRaisingEvents = false;
                }
                catch (Exception ex)
                {
                    watcher.EnableRaisingEvents = false;
                    _watcher.TrySetException(ex);
                }

            };

            return _watcher.Task;
        }



        private static bool WaitForFileAvailable(string path, TimeSpan timeout)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (sw.Elapsed < timeout)
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        Task.Delay(500).Wait();
                        continue;
                    }

                    // If file has temporary extension used by browser - wait
                    string ext = Path.GetExtension(path);
                    if (ext.Equals(".crdownload", StringComparison.OrdinalIgnoreCase) ||
                        ext.Equals(".part", StringComparison.OrdinalIgnoreCase) ||
                        ext.Equals(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        Task.Delay(1000).Wait();
                        continue;
                    }

                    // Try open exclusively
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
                    {
                        if (fs.Length > 0) return true;
                    }
                }
                catch
                {
                    // locked -> wait
                    Task.Delay(1000).Wait();
                }
            }
            return false;
        }
    }
}
