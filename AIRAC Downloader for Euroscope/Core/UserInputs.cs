
using System;
using System.Collections.Generic;
using System.Text;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    public class PackageInputs
    {
        public EuroscopeInputs thisES = new();
        public VccsInputs thisVCCS = new();
        public AeroNavInputs thisAN = new();
        public class EuroscopeInputs
        {
            public string Callsign { get; set; }
            public string Realname { get; set; }
            public string Certificate { get; set; }
            public string Password { get; set; }
            public string Facility { get; set; }
            public string Rating { get; set; }
            public string Hoppie { get; set; }
            public List<string> Plugins { get; set; } = [];
            public class Sound
            {
                public string SoundPath { get; set; }
                public int SoundType { get; set; }
            }

            public List<Sound> Sounds { get; set; } = new();
        }

        public class VccsInputs
        {
            public string Nickname { get; set; }
            public uint G2Aptt { get; set; }
            public uint G2Gptt { get; set; }
            public string CaptureMode { get; set; }
            public string CaptureDevice { get; set; }
            public string PlaybackMode { get; set; }
            public string PlaybackDevice { get; set; }
        }

        public class AeroNavInputs
        {
            public string VACC { get; set; }
            public string Package { get; set; }
            public string Folder { get; set; }
        }
    }

    public class OldConfigVersions
    {
        public class V1_1_PackageInputs
        {
            public EuroscopeInputs thisES = new();
            public VccsInputs thisVCCS = new();
            public AeroNavInputs thisAN = new();
            public class EuroscopeInputs
            {
                public string Callsign { get; set; }
                public string Realname { get; set; }
                public string Certificate { get; set; }
                public string Password { get; set; }
                public string Facility { get; set; }
                public string Rating { get; set; }
                public string Hoppie { get; set; }
                public List<string> Plugins { get; set; } = [];
                public List<(string Sound, int Soundtype)> Sounds { get; set; } = new List<(string Sound, int Soundtype)>();
            }
            public class VccsInputs
            {
                public string Nickname { get; set; }
                public uint G2Aptt { get; set; }
                public uint G2Gptt { get; set; }
                public string CaptureMode { get; set; }
                public string CaptureDevice { get; set; }
                public string PlaybackMode { get; set; }
                public string PlaybackDevice { get; set; }
            }

            public class AeroNavInputs
            {
                public string VACC { get; set; }
                public string Package { get; set; }
                public string Folder { get; set; }
            }
        }
    }
}
