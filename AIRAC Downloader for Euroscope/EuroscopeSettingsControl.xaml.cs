using AIRAC_Downloader_for_Euroscope.Core;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace AIRAC_Downloader_for_Euroscope
{
    /// <summary>
    /// Interaktionslogik für EuroscopeSettingsControl.xaml
    /// </summary>
    public partial class EuroscopeSettingsControl : UserControl, INotifyPropertyChanged
    {
        private PackageInputs.EuroscopeInputs currentInputs = new();
        public PackageInputs.EuroscopeInputs CurrentInputs
        {
            get => currentInputs;
            set
            {
                currentInputs = value;
                OnPropertyChanged();
            }
        }

        //Custom Sounds
        public static List<string> SoundTypes { get; } = new()
        {
            "Handoff Request",
            "Handoff Accept",
            "Conflict Alert",
            "Radio Message",
            "Private Message",
            "ATC Message",
            "Broadcast Message",
            "Landline request",
            "Supervisor call",
            "Connected",
            "Disconnected",
            "Ongoing coordination request",
            "Ongoing coordination accepted",
            "Ongoing coordination refused",
            "New ATIS message",
            "Handoff Refused",
            "Pointout",
            "Startup"
        };
        public class SoundEntry : INotifyPropertyChanged
        {
            private bool _isSelected;
            public bool IsSelected
            {
                get => _isSelected;
                set
                {
                    if (_isSelected != value)
                    {
                        _isSelected = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                    }
                }
            }

            private bool _isEnabled;
            public bool IsEnabled
            {
                get => _isEnabled;
                set
                {
                    if (_isEnabled != value)
                    {
                        _isEnabled = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
                    }
                }
            }


            public string SoundFile { get; set; }
            public string SoundType { get; set; }


            public event PropertyChangedEventHandler PropertyChanged;
        }

        public ObservableCollection<SoundEntry> Sounds { get; set; } = new();

        //Custom Plugins
        public class PluginEntry : INotifyPropertyChanged
        {
            private bool _isSelected;
            public bool IsSelected
            {
                get => _isSelected;
                set
                {
                    if (_isSelected != value)
                    {
                        _isSelected = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
                    }
                }
            }



            private bool _isEnabled;
            public bool IsEnabled
            {
                get => _isEnabled;
                set
                {
                    if (_isEnabled != value)
                    {
                        _isEnabled = value;
                        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEnabled)));
                    }
                }
            }


            public string PluginPath { get; set; }


            public event PropertyChangedEventHandler PropertyChanged;
        }

        public ObservableCollection<PluginEntry> Plugins { get; set; } = new();

        public ObservableCollection<string> Facilities { get; set; } = new()
        {
            "Observer",
            "Flight Service Station",
            "Clearance/Delivery",
            "Ground",
            "Tower",
            "Approach/Departure",
            "Center",
            ""
        };

        public ObservableCollection<string> Ratings { get; set; } = new()
        {
            "Observer",
            "Ground/Delivery (STU1)",
            "Tower Controller (STU2)",
            "TMA Controller (STU3)",
            "Enroute Controller (CTR1)",
            "Controller 2(not in use)",
            "Senior controller (CTR3)",
            "Instructor 1",
            "Instructor 2",
            "Instructor 3",
            "Supervisor",
            "Administrator",
            ""
        };

        public EuroscopeSettingsControl()
        {
            InitializeComponent();
            DataContext = this;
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
        public async Task LoadInputs(PackageInputs.EuroscopeInputs inputs)
        {
            CurrentInputs = inputs;

            // Update Sounds Datagrid with the values of CurrentInputs.Sounds
            Sounds.Clear();
            foreach (var sound in CurrentInputs.Sounds)
            {
                Sounds.Add(new SoundEntry()
                {
                    SoundType = SoundTypes[sound.SoundType + 1], // + 1 because Euroscope SoundTypes start counting at 1 and not 0
                    SoundFile = sound.SoundPath,
                    IsSelected = false
                });
            }

            // Update Plugins Datagrid with the values of CurrentInputs.Plugins
            Plugins.Clear();
            foreach (var plugin in CurrentInputs.Plugins)
            {
                Plugins.Add(new PluginEntry()
                {
                    PluginPath = plugin,
                    IsSelected = false
                });
            }
        }

        // Update CurrentInputs variable in regards of G2A and G2G PTT keys and return the inputs of the UI as a VccsInputs object.
        public PackageInputs.EuroscopeInputs StoreInputs()
        {
            //Update Sounds
            CurrentInputs.Sounds.Clear();
            foreach (var sound in Sounds)
            {
                CurrentInputs.Sounds.Add(new PackageInputs.EuroscopeInputs.Sound()
                {
                    SoundType = SoundTypes.IndexOf(sound.SoundType) - 1, // - 1 because Euroscope SoundTypes start counting at 1 and not 0
                    SoundPath = sound.SoundFile
                });
            }

            //Update Plugins
            CurrentInputs.Plugins.Clear();
            foreach (var plugin in Plugins)
            {
                CurrentInputs.Plugins.Add(plugin.PluginPath);
            }
            return CurrentInputs;
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (sender == Password)
                CurrentInputs.Password = Password.Password;
            else if (sender == Hoppie)
                CurrentInputs.Hoppie = Hoppie.Password;
        }

        /// <summary>
        /// Checks if all checkboxes in the provided collection are checked, unchecked, or a mix of both.
        /// </summary>
        /// <param name="checkboxes">The collection of checkboxes to check.</param>
        /// <returns>True if all are checked, false if all are unchecked, null if a mix.</returns>
        private bool? IsAllChecked(IEnumerable<FrameworkElement> checkboxes)
        {
            int checkedCount = 0;
            int checkBoxesCount = 0;

            foreach (var chk in checkboxes)
            {
                var chkCast = chk as CheckBox;
                if (chkCast != null && chkCast.IsChecked == true)
                {
                    checkedCount++;
                }
                if (chkCast != null)
                {
                    checkBoxesCount++;
                }
            }

            if (checkedCount == 0)
            {
                return false;
            }
            else if (checkedCount == checkBoxesCount)
            {
                return true;
            }
            else
            {
                return null;
            }
        }

        // -------------------------------
        // Soundslist
        // -------------------------------

        // -------------
        // Select Column
        // -------------
        // Update Select All Header if Datagrid checkbox changes
        private void Sound_UpdateSelectAllHeader()
        {
            int IsSelectedCount = 0;
            foreach (SoundEntry sound in Sounds)
            {
                if (sound.IsSelected)
                {
                    IsSelectedCount++;
                }
            }
            if (IsSelectedCount == 0)
            {
                CheckSelectAllSounds.IsChecked = false;
            }
            else if (IsSelectedCount == Sounds.Count)
            {
                CheckSelectAllSounds.IsChecked = true;
            }
            else
            {
                CheckSelectAllSounds.IsChecked = null;
            }
        }

        // If Datagrid Checkbox changes update corresponding SoundEntry and call Header Updater
        private void SoundsList_CurrentCellIsSelectedChanged(object sender, EventArgs e)
        {
            var cb = sender as CheckBox;
            if (cb == null)
                return;

            var entry = cb.DataContext as SoundEntry;
            if (entry == null)
                return;

            // neuen Wert direkt übernehmen
            entry.IsSelected = cb.IsChecked == true;

            // jetzt Header aktualisieren
            Sound_UpdateSelectAllHeader();
        }

        //Update Cell Checkboxes when Header Checkbox clicked
        private void CheckSelectAllSounds_Toggled(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EuroscopeSettingsControl vm)
                return;

            bool newValue = ((CheckBox)sender).IsChecked == true;

            foreach (var sound in vm.Sounds)
                sound.IsSelected = newValue;
        }

        private void Click_RemoveSoundRow(object sender, RoutedEventArgs e)
        {
            var toRemove = Sounds.Where(s => s.IsSelected).ToList();
            foreach(var sound in toRemove)
                Sounds.Remove(sound);

            Sound_UpdateSelectAllHeader();
        }






        // -------------------------------
        // Pluginslist
        // -------------------------------

        // -------------
        // Select Column
        // -------------
        // Update Select All Header if Datagrid checkbox changes
        private void Plugin_UpdateSelectAllHeader()
        {
            int IsSelectedCount = 0;
            foreach (PluginEntry Plugin in Plugins)
            {
                if (Plugin.IsSelected)
                {
                    IsSelectedCount++;
                }
            }
            if (IsSelectedCount == 0)
            {
                CheckSelectAllPlugins.IsChecked = false;
            }
            else if (IsSelectedCount == Plugins.Count)
            {
                CheckSelectAllPlugins.IsChecked = true;
            }
            else
            {
                CheckSelectAllPlugins.IsChecked = null;
            }
        }

        // If Datagrid Checkbox changes update corresponding PluginEntry and call Header Updater
        private void PluginsList_CurrentCellIsSelectedChanged(object sender, EventArgs e)
        {
            var cb = sender as CheckBox;
            if (cb == null)
                return;

            var entry = cb.DataContext as PluginEntry;
            if (entry == null)
                return;

            // neuen Wert direkt übernehmen
            entry.IsSelected = cb.IsChecked == true;

            // jetzt Header aktualisieren
            Plugin_UpdateSelectAllHeader();
        }

        //Update Cell Checkboxes when Header Checkbox clicked
        private void CheckSelectAllPlugins_Toggled(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EuroscopeSettingsControl vm)
                return;

            bool newValue = ((CheckBox)sender).IsChecked == true;

            foreach (var Plugin in vm.Plugins)
                Plugin.IsSelected = newValue;
        }

        //Update Cell Checkboxes when Header Checkbox clicked
        private void CheckEnableAllPlugins_Toggled(object sender, RoutedEventArgs e)
        {
            if (DataContext is not EuroscopeSettingsControl vm)
                return;

            bool newValue = ((CheckBox)sender).IsChecked == true;

            foreach (var Plugin in vm.Plugins)
                Plugin.IsEnabled = newValue;
        }

        private void Click_RemovePluginRow(object sender, RoutedEventArgs e)
        {
            var toRemove = Plugins.Where(s => s.IsSelected).ToList();
            foreach (var Plugin in toRemove)
                Plugins.Remove(Plugin);

            Plugin_UpdateSelectAllHeader();
        }
    }
}