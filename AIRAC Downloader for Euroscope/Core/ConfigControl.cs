using System.Configuration;
using System.Diagnostics;
using System.DirectoryServices.ActiveDirectory;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    public class ConfigControl
    {
        //Version of current Json Config File
        private static string currentVersion = "V1.2";
        //new Json Config File
        private static readonly string JsonConfigFName = "AIRAC Downloader Configuration.json";
        private static readonly string JsonConfigPath = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath), JsonConfigFName);
        //old Config File
        private static readonly string dotConfigFName= "AIRAC Downloader for Euroscope.dll.config";
        private static readonly string dotConfigPath = Path.Combine(Path.GetDirectoryName(Environment.ProcessPath), dotConfigFName);


        //Class to be used for import and export of configs
        public class Config
        {
            public PackageInputs.EuroscopeInputs thisES { get; set; } = new();
            public PackageInputs.VccsInputs thisVCCS { get; set; } = new();
            public PackageInputs.AeroNavInputs thisAN { get; set; } = new();
            
            // Config Version
            public string Version { get; set; }
        }

        //
        // Get Config from old .config Files
        //
        private static string? GetSetting(string? checkbox, string key)
        {
            if (ConfigurationManager.AppSettings[checkbox] == "true" || checkbox is null)
            {
                return ConfigurationManager.AppSettings[key];
            }
            return null;
        }

        /// <summary>
        /// Creates a Json File to Safe current Userinputs
        /// </summary>
        /// <param name="datas">The filled ConfigControl.Config Class to be safed</param>
        public static void ExportIntoJson(Config datas)
        {
            string path = JsonConfigPath;
            datas.Version = currentVersion;
            string Json = JsonSerializer.Serialize(datas, new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
            if (File.Exists(path)) File.Delete(path);
            File.WriteAllText(path, Json);
        }

        /// <summary>
        /// Imports the Config Json File
        /// </summary>
        /// <returns>The filled ConfigControl.Config Class from the safed parameters</returns>
        public static Config ImportControl()
        {
            if (!File.Exists(JsonConfigPath))
            {
                return null;
            }
            string Jsonfile = File.ReadAllText(JsonConfigPath);
            Config importConfig = JsonSerializer.Deserialize<Config>(Jsonfile, new JsonSerializerOptions
            {
                WriteIndented = true,
                IncludeFields = true,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
            if (importConfig.Version.ToString() != currentVersion) throw new Exception("Config outdated. Please update at Program Startup");
            return importConfig;
        }


        //##############
        //Config Updater
        //##############


        /// <summary>
        /// Checks if a deprecated Config File or older Version exists
        /// </summary>
        /// <returns>Boolean if Config is old</returns>
        public static bool ExistsOldConfig()
        {
            //old .conf config files
            string[] oldConfigFiles = Directory.GetFiles(
                Path.GetDirectoryName(Environment.ProcessPath),
                dotConfigFName,
                SearchOption.TopDirectoryOnly);

            //old .json config files
            string[] oldVersion = Directory.GetFiles(
                Path.GetDirectoryName(Environment.ProcessPath),
                JsonConfigFName,
                SearchOption.TopDirectoryOnly);
            
            //check for old version and return true
            if (oldConfigFiles.Length > 0)
            {
                return true;
            }
            foreach (string filename in oldVersion)
            {
                Config Configuration = JsonSerializer.Deserialize<Config>(File.ReadAllText(filename));
                if (currentVersion != Configuration.Version) return true;
            }


            return false;
        }

        /// <summary>
        /// Detects old Config Files or old versions and updates automatically to the most current version
        /// </summary>
        public static void UpdateOldConfigs()
        {
            string[] configs = [];
            if (File.Exists(dotConfigFName))
            {
                configs = configs.Append(dotConfigFName).ToArray();
            }
            if (File.Exists(JsonConfigFName))
            {
                configs = configs.Append(JsonConfigFName).ToArray();
            }

            if (configs.Length > 1) throw new Exception("Update failed: more than one config file existing in program folder");
            if (configs.Length == 0) throw new FileNotFoundException("No config file existing");
            if (configs[0].EndsWith(".config"))
            {
                Config updatedConfig = new Config();
                updatedConfig.Version = currentVersion;

                //Decoding for Password
                Encoding enc = new UTF8Encoding(true, true);
                var parts = GetSetting("password_cb", "password_tb").Split(new[] { ',' } , StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0)
                {
                    byte[] bytes = Array.ConvertAll(parts, p => byte.Parse(p));
                    updatedConfig.thisES.Password = enc.GetString(bytes);
                }
                //Euroscope Part
                updatedConfig.thisES.Callsign = GetSetting("callsign_cb", "callsign_tb");
                updatedConfig.thisES.Realname = GetSetting("realname_cb", "realname_tb");
                updatedConfig.thisES.Certificate = GetSetting("certificate_cb", "certificate_tb");
                updatedConfig.thisES.Facility = GetSetting("facility_cb", "facility_dd");
                updatedConfig.thisES.Rating = GetSetting("rating_cb", "rating_dd");
                updatedConfig.thisES.Hoppie = GetSetting("hoppie_cb", "hoppie_tb");

                if (GetSetting("plugin1_cb", "p1_tb") is not null) //Add second Plugin if is not null
                {
                    updatedConfig.thisES.Plugins.Add(GetSetting("plugin1_cb", "p1_tb"));
                }
                
                if (GetSetting("plugin2_cb", "p2_tb") is not null) //Add second Plugin if is not null
                {
                    updatedConfig.thisES.Plugins.Add(GetSetting("plugin2_cb", "p2_tb"));
                }
                if (GetSetting("plugin3_cb", "p3_tb") is not null) //Add third Plugin if is not null
                {
                    updatedConfig.thisES.Plugins.Add(GetSetting("plugin3_cb", "p3_tb"));
                }

                if(GetSetting("sound1_cb", "s1_tb") is not null)
                {
                    PackageInputs.EuroscopeInputs.Sound sound1 = new();
                    sound1.SoundPath = GetSetting("sound1_cb", "s1_tb");
                    sound1.SoundType = Int32.Parse(GetSetting("sound1_cb", "sound_dd_1"));

                    updatedConfig.thisES.Sounds.Add(sound1);
                }
                if (GetSetting("sound2_cb", "s2_tb") is not null)
                {
                    PackageInputs.EuroscopeInputs.Sound sound2 = new();
                    sound2.SoundPath = GetSetting("sound2_cb", "s2_tb");
                    sound2.SoundType = Int32.Parse(GetSetting("sound2_cb", "sound_dd_2"));

                    updatedConfig.thisES.Sounds.Add(sound2);
                }
                if (GetSetting("sound3_cb", "s3_tb") is not null)
                {
                    PackageInputs.EuroscopeInputs.Sound sound3 = new();
                    sound3.SoundPath = GetSetting("sound3_cb", "s3_tb");
                    sound3.SoundType = Int32.Parse(GetSetting("sound3_cb", "sound_dd_3"));

                    updatedConfig.thisES.Sounds.Add(sound3);
                }


                //VCCS Part
                updatedConfig.thisVCCS.Nickname = GetSetting("nickname_cb", "nickname_tb");
                updatedConfig.thisVCCS.CaptureMode = GetSetting("capture_mode_cb", "capture_mode_dd");
                updatedConfig.thisVCCS.CaptureDevice = GetSetting("capture_device_cb", "capture_device_dd");
                updatedConfig.thisVCCS.PlaybackMode = GetSetting("playback_mode_cb", "playback_mode_dd");
                updatedConfig.thisVCCS.PlaybackDevice = GetSetting("playback_device_cb", "playback_device_dd");

                //AeroNav Part
                updatedConfig.thisAN.VACC = GetSetting(null, "vacc_dd");
                updatedConfig.thisAN.Package = GetSetting(null, "pack_dd");
                updatedConfig.thisAN.Folder = GetSetting(null, "save_to_tb");


                //Serialize updatedConfig into Json and save to StartupPath
                ExportIntoJson(updatedConfig);

                File.Delete(dotConfigPath);
            }
            else
            {
                string json = File.ReadAllText(configs[0]);
                using JsonDocument doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("Version", out var versionElement))
                {
                    throw new Exception("Config-version of Json file not supported");
                }

                string? version = versionElement.GetString();
                if (version == "V1.1")
                {
                    OldConfigVersions.V1_1_PackageInputs? oldVersions = JsonSerializer.Deserialize<OldConfigVersions.V1_1_PackageInputs>(json, new JsonSerializerOptions
                    {
                        WriteIndented = true,
                        IncludeFields = true,
                        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
                    });
                    if (oldVersions == null)
                    {
                        throw new Exception("Config-version of Json file not supported");
                    }

                    Config updatedConfig = new Config();
                    updatedConfig.Version = currentVersion;
                    //Euroscope Part
                    var oldEs = oldVersions.thisES;
                    var newEs = updatedConfig.thisES;
                    if (oldEs != null && newEs != null)
                    {
                        newEs.Realname = oldEs.Realname;
                        newEs.Callsign = oldEs.Callsign;
                        newEs.Certificate = oldEs.Certificate;
                        newEs.Password = oldEs.Password;
                        newEs.Facility = oldEs.Facility;
                        newEs.Rating = oldEs.Rating;
                        newEs.Hoppie = oldEs.Hoppie;
                        newEs.Plugins = oldEs.Plugins;
                        newEs.Sounds = oldEs.Sounds?.Select(sound => new PackageInputs.EuroscopeInputs.Sound
                        {
                            SoundPath = sound.Sound,
                            SoundType = sound.Soundtype
                        }).ToList() ?? new List<PackageInputs.EuroscopeInputs.Sound>();
                    }

                    //Copy VCCS and AeroNav Part, because there were no changes in these parts
                    updatedConfig.thisVCCS.Nickname = oldVersions.thisVCCS.Nickname;
                    updatedConfig.thisVCCS.G2Aptt = oldVersions.thisVCCS.G2Aptt;
                    updatedConfig.thisVCCS.G2Gptt = oldVersions.thisVCCS.G2Gptt;
                    updatedConfig.thisVCCS.CaptureMode = oldVersions.thisVCCS.CaptureMode;
                    updatedConfig.thisVCCS.CaptureDevice = oldVersions.thisVCCS.CaptureDevice;
                    updatedConfig.thisVCCS.PlaybackMode = oldVersions.thisVCCS.PlaybackMode;
                    updatedConfig.thisVCCS.PlaybackDevice = oldVersions.thisVCCS.PlaybackDevice;
                    updatedConfig.thisAN.VACC = oldVersions.thisAN.VACC;
                    updatedConfig.thisAN.Package = oldVersions.thisAN.Package;
                    updatedConfig.thisAN.Folder = oldVersions.thisAN.Folder;

                    //Serialize updatedConfig into Json and save to StartupPath
                    ExportIntoJson(updatedConfig);

                }
                else
                {
                    throw new Exception("Config-version of Json file not supported");
                }
            }
        }
    }
}
