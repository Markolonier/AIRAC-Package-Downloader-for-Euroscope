using AIRAC_Downloader_for_Euroscope;
using AIRAC_Downloader_for_Euroscope.Core;
using System.IO;
using System.Windows.Controls;

namespace AIRAC_Downloader.Code.Core
{
    public class Injector
    {

        enum EuroscopePrfArea
        {
            ASRFastKeys,
            Plugins,
            RecentFiles,
            Settings,
            Sounds,
            TeamSpeakVccs,
            LastSession
        }


        private static Dictionary<(string, string), string> ParseEuroscopePrf(string ProfileFile)
        {
            Dictionary<(string, string), string> ParsedProfile = new();

            if(!File.Exists(ProfileFile))
                throw new FileNotFoundException(ProfileFile);

            IEnumerable<string> lines = File.ReadLines(ProfileFile);
            foreach(string line in lines)
            {
                if (!line.IsWhiteSpace())
                {
                    string[] lineContent = line.Split("\t");
                    ParsedProfile[(lineContent[0], lineContent[1])] = String.Join(" ", lineContent, startIndex: 2, lineContent.ToList().Count - 2); //Some Values contain spaces
                }
            }

            return ParsedProfile;
        }

        private static void WriteToEuroScopePrf(string ProfileFile, Dictionary<(string, string), string> Content)
        {
            if (!File.Exists(ProfileFile)) throw new FileNotFoundException(ProfileFile);

            File.WriteAllLines(ProfileFile, Content.Select(entry =>
                $"{entry.Key.Item1}\t{entry.Key.Item2}\t{entry.Value}"));
        }


        /// <summary>
        /// Injects all Data into the unpacked package
        /// </summary>
        /// <param name="toInject"></param>
        /// <param name="PackageFolder"></param>
        public static void InjectAllDatas(PackageInputs toInject, string PackageFolder)
        {
            //List of all Profiles
            string[] files = Directory.GetFiles(PackageFolder, "*.prf", SearchOption.AllDirectories);

            foreach(string file in files)
            {
                Dictionary<(string, string), string> newProfileContent = ParseEuroscopePrf(file);


                // Always to set
                {
                    newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "connecttype")] = "0";
                    newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "server")] = "AUTOMATIC";
                }



                // General EuroScope Setup
                {
                    if (toInject.thisES.Callsign is not null && !toInject.thisES.Callsign.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "callsign")] = toInject.thisES.Callsign;

                    if (toInject.thisES.Realname is not null && !toInject.thisES.Realname.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "realname")] = toInject.thisES.Realname;

                    if (toInject.thisES.Certificate is not null && !toInject.thisES.Certificate.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "certificate")] = toInject.thisES.Certificate;

                    if (toInject.thisES.Password is not null && !toInject.thisES.Password.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "password")] = toInject.thisES.Password;

                    if (toInject.thisES.Facility is not null && !toInject.thisES.Facility.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "facility")] = MainWindow.Instance.EuroscopeSettigs.Facilities.IndexOf(toInject.thisES.Facility).ToString();


                    if (toInject.thisES.Rating is not null && !toInject.thisES.Facility.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.LastSession.ToString(), "rating")] = MainWindow.Instance.EuroscopeSettigs.Ratings.IndexOf(toInject.thisES.Rating).ToString();

                    if (toInject.thisES.Sounds is not null && toInject.thisES.Sounds.Count > 0)
                    {
                        foreach (var sound in toInject.thisES.Sounds)
                        {
                            newProfileContent[(EuroscopePrfArea.Sounds.ToString(), $"Sound{sound.SoundType}")] = sound.SoundPath;
                        }
                    }

                    if (toInject.thisES.Plugins is not null && toInject.thisES.Plugins.Count > 0)
                    {
                        // gives the highest Plugin index in the prf file.
                        // e.g.:
                        // Plugins	Plugin0	\first.dll
                        // Plugins	Plugin1	\first.dll
                        // Plugins	Plugin2	\first.dll
                        // will return 2
                        // idk how. Go, ask AI!
                        int highestPluginIndex = newProfileContent.Keys
                            .Where(key => key.Item1 == EuroscopePrfArea.Plugins.ToString()
                                && key.Item2.StartsWith("Plugin", StringComparison.Ordinal))
                            .Select(key => key.Item2["Plugin".Length..])
                            .Where(suffix => int.TryParse(suffix, out _))
                            .Select(int.Parse)
                            .DefaultIfEmpty(-1)
                            .Max();
                        foreach (string plugin in toInject.thisES.Plugins)
                        {
                            highestPluginIndex++;
                            newProfileContent[(EuroscopePrfArea.Plugins.ToString(), $"Plugin{highestPluginIndex}")] = plugin;
                        }
                    }
                }



                // VCCS Content
                {
                    if (toInject.thisVCCS.Nickname is not null && !toInject.thisVCCS.Nickname.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "Ts3NickName")] = toInject.thisVCCS.Nickname;

                    if (toInject.thisVCCS.G2Aptt != 0)
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "Ts3G2APtt")] = toInject.thisVCCS.G2Aptt.ToString();

                    if (toInject.thisVCCS.G2Gptt != 0)
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "Ts3G2GPtt")] = toInject.thisVCCS.G2Gptt.ToString();

                    if (toInject.thisVCCS.PlaybackMode is not null && !toInject.thisVCCS.PlaybackMode.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "PlaybackMode")] = toInject.thisVCCS.PlaybackMode;

                    if (toInject.thisVCCS.PlaybackDevice is not null && !toInject.thisVCCS.PlaybackDevice.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "PlaybackDevice")] = toInject.thisVCCS.PlaybackDevice;

                    if (toInject.thisVCCS.CaptureMode is not null && !toInject.thisVCCS.CaptureMode.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "CaptureMode")] = toInject.thisVCCS.CaptureMode;

                    if (toInject.thisVCCS.CaptureDevice is not null && !toInject.thisVCCS.CaptureDevice.IsWhiteSpace())
                        newProfileContent[(EuroscopePrfArea.TeamSpeakVccs.ToString(), "CaptureDevice")] = toInject.thisVCCS.CaptureDevice;
                }



                // Write into PRF-File
                WriteToEuroScopePrf(file, newProfileContent);
            }




            //Hoppie
            if (toInject.thisES.Hoppie is not null)
            {
                var all_folders = Directory.GetDirectories(PackageFolder, "*", SearchOption.AllDirectories);
                
                foreach (string folder in all_folders)
                {
                    if(Directory.GetFiles(folder).ToList().Exists(x => x.Contains("TopSkyCPDLChoppieCode")))
                    {
                        var template = Path.Combine(folder, "TopSkyCPDLChoppieCode.template.txt");
                        var file = Path.Combine(folder, "TopSkyCPDLChoppieCode.txt");
                        if (File.Exists(template)) File.Delete(template);

                        File.WriteAllText(file, toInject.thisES.Hoppie);

                    }
                }
            }
        }
    }
}