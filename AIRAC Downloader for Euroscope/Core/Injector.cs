using System.IO;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    public class Injector
    {
        /// <summary>
        /// Shows the Highest index of an keyWord in a prf file.
        /// e.g.:
        /// Plugins	Plugin0	\first.dll
        /// Plugins	Plugin1	\first.dll
        /// Plugins	Plugin2	\first.dll
        /// will return 2
        /// </summary>
        /// <param name="content">String of the prf file</param>
        /// <param name="keyWord">keyWord where the highest index is required of</param>
        /// <returns>Int of the highest Keyword</returns>
        private static int GetHighestIndex(string content, string keyWord)
        {

            //Splitting the content to receive ["0 \Link\to\first.dll", "1 \Link\to\second.dll", "2 \Link\to\third.dll"] need to parse the integer before the first whitespace
            string[] Splits = content.Split(keyWord);

            int Count = 0; // Highest number
            int currentNum = 0; // number of current iteration
            foreach (string Split in Splits)
            {
                try
                {
                    // Splitting at the first Whitespace between the current Plugin Index and the Link to the DLL File. And parsing the Pluginindex into an integer
                    currentNum = Int32.Parse(Split.Split("\t")[0]);
                    if (currentNum > Count) Count = currentNum; //set the count if Plugin Index is higher
                }
                catch { } // Some Plugins contain e.g.: "Plugins Plugin0Display0 Ground Radar display" catching these. They are not relevant because they are always following a .dll path entry
            }

            return Count;
        }

        /// <summary>
        /// Injects all Data into the unpacked package
        /// </summary>
        /// <param name="ToInject"></param>
        /// <param name="PackageFolder"></param>
        public static void InjectAllDatas(PackageInputs ToInject, string ICAO)
        {
            //List of all Profiles
            string[] files = Directory.GetFiles(ToInject.thisAN.Package, "*.prf", SearchOption.AllDirectories);

            
            string GeneralProfileString = ""; //Content to be injected into all Profiles

            //Add Euroscope Content to Profile content
            GeneralProfileString += $"LastSession\tconnecttype\t0{Environment.NewLine}";
            GeneralProfileString += $"LastSession\tserver\tAUTOMATIC{Environment.NewLine}";
            
            if (ToInject.thisES.Sounds is not null && ToInject.thisES.Sounds.Count > 0)
            {
                foreach (var sound in ToInject.thisES.Sounds)
                {
                    GeneralProfileString += $"Sounds\tSound{sound.SoundType}\t{sound.SoundPath}{Environment.NewLine}";
                }
            }

            if (ToInject.thisES.Callsign is not null)
            {
                GeneralProfileString += $"LastSession\tcallsign\t{ToInject.thisES.Callsign}{Environment.NewLine}";
            }
            if (ToInject.thisES.Realname is not null)
            {
                GeneralProfileString += $"LastSession\trealname\t{ToInject.thisES.Realname}{Environment.NewLine}";
            }
            if (ToInject.thisES.Certificate is not null)
            {
                GeneralProfileString += $"LastSession\tcertificate\t{ToInject.thisES.Certificate}{Environment.NewLine}";
            }
            if (ToInject.thisES.Password is not null)
            {
                GeneralProfileString += $"LastSession\tpassword\t{ToInject.thisES.Password}{Environment.NewLine}";
            }
            if (ToInject.thisES.Facility is not null)
            {
                GeneralProfileString += $"LastSession\tfacility\t{ToInject.thisES.Facility}{Environment.NewLine}";
            }
            if (ToInject.thisES.Rating is not null)
            {
                GeneralProfileString += $"LastSession\trating\t{ToInject.thisES.Rating}{Environment.NewLine}";
            }



            //VCCS Content
            if (ToInject.thisVCCS.Nickname is not null)
            {
                GeneralProfileString += $"TeamSpeakVccs\tTs3NickName\t{ToInject.thisVCCS.Nickname}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.G2Aptt != 0)
            {
                GeneralProfileString += $"TeamSpeakVccs\tTs3G2APtt\t{ToInject.thisVCCS.G2Aptt}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.G2Gptt != 0)
            {
                GeneralProfileString += $"TeamSpeakVccs\tTs3G2GPtt\t{ToInject.thisVCCS.G2Gptt}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.PlaybackMode is not null)
            {
                GeneralProfileString += $"TeamSpeakVccs\tPlaybackMode\t{ToInject.thisVCCS.PlaybackMode}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.PlaybackDevice is not null)
            {
                GeneralProfileString += $"TeamSpeakVccs\tPlaybackDevice\t{ToInject.thisVCCS.PlaybackDevice}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.CaptureMode is not null)
            {
                GeneralProfileString += $"TeamSpeakVccs\tCaptureMode\t{ToInject.thisVCCS.CaptureMode}{Environment.NewLine}";
            }
            if (ToInject.thisVCCS.CaptureDevice is not null)
            {
                GeneralProfileString += $"TeamSpeakVccs\tCaptureDevice\t{ToInject.thisVCCS.CaptureDevice}{Environment.NewLine}";
            }


            //
            // Plugins have an counting index. e.g.:
            // Plugins Plugin0 \Link\to\first.dll
            // Plugins Plugin1 \Link\to\second.dll
            // Plugins Plugin2 \Link\to\third.dll
            // Therefore there need to be a scan on a per profile basis for existing plugins.
            foreach (string file in files)
            {

                string PerProfileString = GeneralProfileString;

                //Add Plugins to PerProfileString if Plugins selected
                if (ToInject.thisES.Plugins is not null && ToInject.thisES.Plugins.Count > 0)
                {
                    string Content = File.ReadAllText(file);

                    int PluginsCount = GetHighestIndex(Content, "Plugins\tPlugin");
                    
                    foreach (string plugin in ToInject.thisES.Plugins)
                    {
                        PluginsCount++;
                        PerProfileString += $"Plugins\tPlugin{PluginsCount}\t{plugin}{Environment.NewLine}";
                    }
                }

                File.AppendAllText(file, PerProfileString);

            }




            //Hoppie
            if (ToInject.thisES.Hoppie is not null)
            {
                var all_folders = Directory.GetDirectories(ToInject.thisAN.Package, "*", SearchOption.AllDirectories);
                
                foreach (string folder in all_folders)
                {
                    if(Directory.GetFiles(folder).ToList().Exists(x => x.Contains("TopSkyCPDLChoppieCode")))
                    {
                        var template = Path.Combine(folder, "TopSkyCPDLChoppieCode.template.txt");
                        if (File.Exists(template)) File.Delete(template);

                        File.WriteAllText(template, ToInject.thisES.Hoppie);

                    }
                }
            }
        }
    }
}