
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace AIRAC_Downloader_for_Euroscope.Core
{
    public class PackageInputs
    {
        public EuroscopeInputs thisES = new();
        public VccsInputs thisVCCS = new();
        public AeroNavInputs thisAN = new();
        public class EuroscopeInputs : INotifyPropertyChanged
        {
            private string _callsign;
            public string Callsign
            {
                get => _callsign;
                set
                {
                    if (_callsign != value)
                    {
                        _callsign = value;
                        OnPropertyChanged(nameof(Callsign));
                    }
                }
            }
            
            private string _realname;
            public string Realname
            {
                get => _realname;
                set
                {
                    if (_realname != value)
                    {
                        _realname = value;
                        OnPropertyChanged(nameof(Realname));
                    }
                }
            }

            private string _certificate;
            public string Certificate
            {
                get => _certificate;
                set
                {
                    if (_certificate != value)
                    {
                        _certificate = value;
                        OnPropertyChanged(nameof(Certificate));
                    }
                }
            }

            private string _password;
            public string Password
            {
                get => _password;
                set
                {
                    if (_password != value)
                    {
                        _password = value;
                        OnPropertyChanged(nameof(Password));
                    }
                }
            }

            private string _facility;
            public string Facility
            {
                get => _facility;
                set
                {
                    if (_facility != value)
                    {
                        _facility = value;
                        OnPropertyChanged(nameof(Facility));
                    }
                }
            }

            private string _rating;
            public string Rating
            {
                get => _rating;
                set
                {
                    if (_rating != value)
                    {
                        _rating = value;
                        OnPropertyChanged(nameof(Rating));
                    }
                }
            }

            private string _hoppie;
            public string Hoppie
            {
                get => _hoppie;
                set
                {
                    if (_hoppie != value)
                    {
                        _hoppie = value;
                        OnPropertyChanged(nameof(Hoppie));
                    }
                }
            }

            private List<string> _plugins = new();
            public List<string> Plugins
            {
                get => _plugins;
                set
                {
                    if (_plugins != value)
                    {
                        _plugins = value;
                        OnPropertyChanged(nameof(Plugins));
                    }
                }
            }


            public class Sound
            {
                public string SoundPath { get; set; }
                public int SoundType { get; set; }
            }
            private List<Sound> _sounds = new();
            public List<Sound> Sounds
            {
                get => _sounds;
                set
                {
                    if (_sounds != value)
                    {
                        _sounds = value;
                        OnPropertyChanged(nameof(Sounds));
                    }
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }


        public class VccsInputs : INotifyPropertyChanged
        {
            private string _nickname;
            public string Nickname
            {
                get => _nickname;
                set
                {
                    if (_nickname != value)
                    {
                        _nickname = value;
                        OnPropertyChanged(nameof(Nickname));
                    }
                }
            }

            private uint _g2Aptt;
            public uint G2Aptt
            {
                get => _g2Aptt;
                set
                {
                    if (_g2Aptt != value)
                    {
                        _g2Aptt = value;
                        OnPropertyChanged(nameof(G2Aptt));
                    }
                }
            }

            private uint _g2Gptt;
            public uint G2Gptt
            {
                get => _g2Gptt;
                set
                {
                    if (_g2Gptt != value)
                    {
                        _g2Gptt = value;
                        OnPropertyChanged(nameof(G2Gptt));
                    }
                }
            }

            private string _captureMode;
            public string CaptureMode
            {
                get => _captureMode;
                set
                {
                    if (_captureMode != value)
                    {
                        _captureMode = value;
                        OnPropertyChanged(nameof(CaptureMode));
                    }
                }
            }

            private string _captureDevice;
            public string CaptureDevice
            {
                get => _captureDevice;
                set
                {
                    if (_captureDevice != value)
                    {
                        _captureDevice = value;
                        OnPropertyChanged(nameof(CaptureDevice));
                    }
                }
            }

            private string _playbackMode;
            public string PlaybackMode
            {
                get => _playbackMode;
                set
                {
                    if (_playbackMode != value)
                    {
                        _playbackMode = value;
                        OnPropertyChanged(nameof(PlaybackMode));
                    }
                }
            }

            private string _playbackDevice;
            public string PlaybackDevice
            {
                get => _playbackDevice;
                set
                {
                    if (_playbackDevice != value)
                    {
                        _playbackDevice = value;
                        OnPropertyChanged(nameof(PlaybackDevice));
                    }
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public class AeroNavInputs : INotifyPropertyChanged
        {
            private string _vacc;
            public string VACC
            {
                get => _vacc;
                set
                {
                    if (_vacc != value)
                    {
                        _vacc = value;
                        OnPropertyChanged(nameof(VACC));
                    }
                }
            }

            private string _package;
            public string Package
            {
                get => _package;
                set
                {
                    if (_package != value)
                    {
                        _package = value;
                        OnPropertyChanged(nameof(Package));
                    }
                }
            }
            
            private string _folder;
            public string Folder
            {
                get => _folder;
                set
                {
                    if (_folder != value)
                    {
                        _folder = value;
                        OnPropertyChanged(nameof(Folder));
                    }
                }
            }

            public event PropertyChangedEventHandler PropertyChanged;
            private void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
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
