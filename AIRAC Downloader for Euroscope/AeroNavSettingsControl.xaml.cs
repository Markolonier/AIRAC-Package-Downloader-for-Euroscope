using AIRAC_Downloader_for_Euroscope.Core;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace AIRAC_Downloader_for_Euroscope
{
    /// <summary>
    /// Interaktionslogik für AeroNavSettingsControl.xaml
    /// </summary>
    public partial class AeroNavSettingsControl : UserControl, INotifyPropertyChanged
    {
        private PackageInputs.AeroNavInputs _currentInputs = new();
        public PackageInputs.AeroNavInputs CurrentInputs
        {
            get => _currentInputs;
            set
            {
                _currentInputs = value;
                OnPropertyChanged();

            }
        }

        private List<WebsiteScraper.VaccContent>? availableVaccs;
        public List<WebsiteScraper.PackageContent>? availablePackages { get; private set; }

        public ObservableCollection<string> VaccList { get; set; } = new();
        public ObservableCollection<string> PackageList { get; set; } = new();

        public AeroNavSettingsControl()
        {
            InitializeComponent();
            DataContext = this;
            InitVaccList();
        }

        //INotifyPropertyChanged Implementation
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        // -----------------------------------
        // Public methods to load and get the inputs, these are used by the MainWindow to pass the inputs to the UserControl and retrieve them when saving the config.
        // -----------------------------------
        public async Task LoadInputs(PackageInputs.AeroNavInputs inputs)
        {
            CurrentInputs = inputs;
        }
        public PackageInputs.AeroNavInputs StoreInputs()
        {
            return CurrentInputs;
        }

        // -----------------------------------
        // Methods to initialize the DropDown Menues
        // -----------------------------------

        // This method initializes the VACC DropDown Menu, it retrieves the available VACCs from the website and populates the menu with them.
        // It also tries to keep the currently selected item selected after refreshing the list.
        // If there is an error while retrieving the VACCs, it shows a dialog with the error message and a retry button to try again.
        private async void InitVaccList()
        {
            string currentItem = (string)VACC.SelectedValue; // Store the currently selected item to try to keep it selected after refreshing the list.
            VaccList.Clear(); // Clear the list to avoid duplicates when refreshing.

            // Get the available VACCs from the website and populate the menu with them.
            WebsiteScraper scraper = new();
            try
            {
                availableVaccs = WebsiteScraper.GetVaccList();
                if (availableVaccs != null)
                {
                    // Populate the menu with the available VACCs, the menu items are in the format "ICAO || VACC Name".
                    foreach (var vACC in availableVaccs)
                    {
                        VaccList.Add(vACC.ICAO + " || " + vACC.VaccName);
                    }

                    // Enable the menu and try to reselect the currently selected item selected after refreshing the list, if there is no currently selected item, select the first one.
                    VACC.IsEnabled = true;
                    if (currentItem != null)
                    {
                        VACC.SelectedValue = currentItem;
                    }
                    else { VACC.SelectedIndex = 0; }
                    changedVaccSelection(null, null);
                    VACC.SelectionChanged += changedVaccSelection;
                }
            }
            catch (Exception ex)
            {
                MainWindow.Instance.EnqueueDisplayDialog($"Error while retrieving the VACC's maybe you are offline?\n\n {ex.Message}", true, MainWindow.DialogButtons.RetryClose, () => { InitVaccList(); });
            }
        }


        private void changedVaccSelection(object? sender, SelectionChangedEventArgs? e)
        {
            PackageList.Clear();
            WebsiteScraper scraper = new();
            string currentItem = null;
            if (VACC.SelectedIndex != -1)
            {
                currentItem = (string)Package.SelectedValue;
                availablePackages = WebsiteScraper.GetPacksList(availableVaccs[VACC.SelectedIndex].ICAO);
            }
            else
            {
                availablePackages = WebsiteScraper.GetPacksList(availableVaccs[0].ICAO);
            }


            try
            {
                foreach (var package in availablePackages)
                {
                    PackageList.Add(package.PackageName);
                }
            }
            catch { }

            Package.IsEnabled = true;
            if (currentItem != null)
                Package.SelectedValue = currentItem;

            else
            {
                Package.SelectedIndex = 0;
            }
        }


        private async void changedPackageSelection(object sender, SelectionChangedEventArgs e)
        {
            scanNewOfflinePackage(null, null);
            int count = 0;
            while (Package.Items.Count == 0 && count <= 2)
            { await Task.Delay(500); count++; }
            if (Package.SelectedIndex != -1)
            {
                OnlineAirac.Text = $"AIRAC: {availablePackages[Package.SelectedIndex].AIRAC}";
                OnlineVersion.Text = $"Version: {availablePackages[Package.SelectedIndex].Version}";
                OnlineReleased.Text = $"Released: {availablePackages[Package.SelectedIndex].Released}";
            }
            else
            {
                OnlineAirac.Text = $"AIRAC: n/a";
                OnlineVersion.Text = $"Version: n/a";
                OnlineReleased.Text = $"Released: n/a";
            }

            MainWindow.Instance?.ToggleDownloadButton();
        }


        private async void selectNewLocalFolder(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog()
            {
                Multiselect = false,
                Title = "Select local package folder",
            };
            if(dialog.ShowDialog() == true)
            {
                CurrentInputs.Folder = dialog.FolderName;
                MainWindow.Instance?.ToggleDownloadButton();
            }
        }


        private async void scanNewOfflinePackage(object? sender, RoutedEventArgs? e)
        {
            int count = 0;
            while(Package.Items.Count == 0 && count <= 2)
            { await Task.Delay(500); count++; }
            if(Package.Items.Count != 0 && Package.SelectedIndex != -1)
            {
                string path = Path.Combine(PackageFolder.Text, availablePackages[Package.SelectedIndex].ICAO);
                (string rev, string Version, string Date) = CurrentInstalledAirac.getCurrentInstalledAIRAC(path);
                OfflineAirac.Text = $"AIRAC: {rev}";
                OfflineVersion.Text = $"Version: {Version}";
                OfflineReleased.Text = $"Released: {Date}";
            }
            else
            {
                OfflineAirac.Text = $"AIRAC: n/a";
                OfflineVersion.Text = $"Version: n/a";
                OfflineReleased.Text = $"Released: n/a";
            }
            
        }

        
        private void SaveUserConfig(object sender, RoutedEventArgs e)
        {
            MainWindow.Instance?.OnSaveRequested();
        }
    }
}
