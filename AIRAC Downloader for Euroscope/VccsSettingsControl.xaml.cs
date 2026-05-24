using AIRAC_Downloader_for_Euroscope.Core;
using MaterialDesignExtensions.Controls;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.Asio;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace AIRAC_Downloader_for_Euroscope
{
    /// <summary>
    /// Interactionlogic for VccsSettingsControl.xaml
    /// </summary>
    public partial class VccsSettingsControl : UserControl, INotifyPropertyChanged
    {
        // Databinding Object for the UserControl, contains all the inputs for the VCCS package. When set, it updates the UI with the new values.
        private PackageInputs.VccsInputs currentInputs = new();
        public PackageInputs.VccsInputs CurrentInputs
        {
            get => currentInputs;
            set
            {
                currentInputs = value;
                OnPropertyChanged();
            }
        }


        public ObservableCollection<string> InputAudioDevices { get; set; } = new();
        public ObservableCollection<string> InputAudioAPIs { get; set; } = new()
        {
            "",
            "Direct Sound",
            "Windows Audio Session"
        };
        public ObservableCollection<string> OutputAudioDevices { get; set; } = new();
        public ObservableCollection<string> OutputAudioAPIs { get; set; } = new()
        {
            "",
            "Direct Sound",
            "Windows Audio Session"
        };

        // Objects to store the PTT keys for G2A and G2G, when set, it updates the button content with the new key.
        public KeyboardListener.KeyResult? G2aPttKey { get; set; } = null;
        public KeyboardListener.KeyResult? G2gPttKey { get; set; } = null;

        public VccsSettingsControl()
        {
            InitializeComponent();
            DataContext = this;

            var enumerator = new MMDeviceEnumerator();

            //Parse and add Input Devices
            var inputDevices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
            this.InputAudioDevices.Add(""); //Add empty entry for no selection
            foreach (var dev in inputDevices)
            {
                this.InputAudioDevices.Add(dev.FriendlyName);
            }

            //Parse and add Output Devices
            var outputDevices = enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
            this.OutputAudioDevices.Add(""); //Add empty entry for no selection
            foreach (var dev in outputDevices)
            {
                this.OutputAudioDevices.Add(dev.FriendlyName);
            }
        }


        //INotifyPropertyChanged Implementation
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }


        // --------------------------------------
        // Methods to load and store inputs, also used to update the UI when loading new inputs
        // --------------------------------------
        // Load the inputs and Set PTT Key Object and PTT Buttons Content.
        public async Task LoadInputs(PackageInputs.VccsInputs inputs)
        {
            CurrentInputs = inputs;

            G2aPttKey = KeyboardListener.GetKeyFromCode(inputs.G2Aptt);
            G2gPttKey = KeyboardListener.GetKeyFromCode(inputs.G2Gptt);
            G2A.Content = (G2aPttKey != null ? $"G2A PTT: {G2aPttKey.Name}" : "G2A PTT: Not set");
            G2G.Content = (G2gPttKey != null ? $"G2G PTT: {G2gPttKey.Name}" : "G2G PTT: Not set");
        }

        // Update CurrentInputs variable in regards of G2A and G2G PTT keys and return the inputs of the UI as a VccsInputs object.
        public PackageInputs.VccsInputs StoreInputs()
        {
            CurrentInputs.G2Aptt = G2aPttKey?.Code ?? 0;
            CurrentInputs.G2Gptt = G2gPttKey?.Code ?? 0;
            return CurrentInputs;
        }


        // --------------------------------------
        // Event Handlers for the PTT Buttons, opens a key listening dialog and updates the button content and the PTT Key Object with the new key.
        // Also contains Event Handlers for the delete buttons, which reset the PTT Key Object and update the button content.
        // --------------------------------------

        // When the G2A or G2G button is clicked, it opens a key listening dialog and waits for the user to press a key. Once a key is pressed, it updates the corresponding PTT Key Object and the button content.
        private async void G2A_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            G2A.Content = "Press a key for G2A PTT...";
            KeyboardListener.KeyResult? newKey = await KeyboardListener.Instance.ListenAsync(this);
            if (newKey != null)
                G2aPttKey = newKey;

            if(G2aPttKey != null)
                G2A.Content = $"G2A PTT: {G2aPttKey.Name}";
            else
                G2A.Content = "G2A PTT: Not set";
        }
        private async void G2G_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            G2G.Content = "Press a key for G2G PTT...";
            KeyboardListener.KeyResult? newKey = await KeyboardListener.Instance.ListenAsync(this);
            if (newKey != null)
                G2gPttKey = newKey;

            if (G2gPttKey != null)
                G2G.Content = $"G2G PTT: {G2gPttKey.Name}";
            else
                G2G.Content = "G2G PTT: Not set";
        }

        // When the delete button is clicked, it resets the corresponding PTT Key Object and updates the button content to "Not set".
        private void G2Adelete_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            G2aPttKey = null;
            G2A.Content = "G2A PTT: Not set";
        }
        private void G2Gdelete_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            G2gPttKey = null;
            G2G.Content = "G2G PTT: Not set";
        }
    }
}
