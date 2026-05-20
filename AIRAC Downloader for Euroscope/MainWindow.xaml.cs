using AIRAC_Downloader_for_Euroscope.Core;
using MaterialDesignThemes.Wpf;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;

namespace AIRAC_Downloader_for_Euroscope
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private static readonly string SoftwareVersion = "v3.0.0";
        public static MainWindow Instance { get; private set; }

        public MainWindow()
        {
            Instance = this;
            InitializeComponent();

            TitleTextBlock.Text = $"AIRAC Downloader for Euroscope {SoftwareVersion.ToUpper()}";

            GithubUpdate();
            ConfigChecker();

            // Dialog Button Events
            PrimaryDialogButton.Click += (sender, e) =>
            {
                PrimaryDialogButtonAction?.Invoke();
            };
            SecondaryDialogButton.Click += (sender, e) =>
            {
                SecondaryDialogButtonAction?.Invoke();
            };
            // When the dialog is closed, show the next one in the queue if there is one.
            MainDialogHost.DialogClosed += async (sender, e) =>
            {
                await Task.Delay(1); // small delay to ensure that the dialog is fully closed before trying to show the next one, otherwise the Buttons are disabled in the next dialog.
                ShowDisplayDialog();
            };
        }

        private async void GithubUpdate()
        {
            GithubUpdater updater = new();
            GithubUpdater.GithubRelease currentVersion = null;
            try
            {
                currentVersion = await updater.CheckUpdates();
            }
            catch (Exception ex)
            {
                EnqueueDisplayDialog($"Error while trying to check for new Github Releases\n\n{ex.Message}", true, DialogButtons.RetryClose, () => { GithubUpdate(); });
            }
            if (currentVersion.tag_name != SoftwareVersion && currentVersion != null)
                {
                    EnqueueDisplayDialog($"A new version of the AIRAC Downloader for Euroscope is available!\nCurrent version: {SoftwareVersion}, latest version: {currentVersion.tag_name}.\n\nShould it be downloaded and installed now?\n\nGithub Release Notes:\n{currentVersion.body}", false, DialogButtons.YesNo,
                    () =>
                    {
                            try
                            {
                        updater.DownloadUpdate();
                    }
                            catch (Exception ex)
                            {
                                EnqueueDisplayDialog($"Error while trying to download the update:\n\n{ex.Message}", true, DialogButtons.Close);
            }
                        });
        }
        }

        // This method checks if the necessary conditions for enabling the download button are met (a package is selected and a local folder is specified), and enables or disables the button accordingly. It also updates the text of the button to reflect the current package.
        public void ToggleDownloadButton()
        {
            if (AeroNavSettings.Package.SelectedIndex != -1 &&
                !string.IsNullOrEmpty(AeroNavSettings.PackageFolder.Text))
            {
                this.Download.IsEnabled = true;
                this.DownloadButtonText.Text = $"Download now: {AeroNavSettings.availablePackages[AeroNavSettings.Package.SelectedIndex].PackageName}";
            }
            else
            {
                this.Download.IsEnabled = false;
                this.DownloadButtonText.Text = "Download not possible. Select Folder and Package in AeroNav first";
            }
        }

        private async void Download_Click(object sender, RoutedEventArgs e)
        {
            EnqueueDisplayDialog(text: "Please download the .zip-File into your default Download Folder. The rest will be done automatically", false, DialogButtons.Close);
            DownloadWatcher downloader = new(ICAO: AeroNavSettings.availablePackages[AeroNavSettings.Package.SelectedIndex].ICAO,
                targetFolder: AeroNavSettings.PackageFolder.Text,
                null,
                null
            );

            downloader.OpenBrowser();
            try
            {
                await downloader.StartWatcher();
            }
            catch (Exception ex)
            {
                EnqueueDisplayDialog(ex.Message, true, DialogButtons.Close);
            }


            Injector.Data injectionData = new(
                callsign: EuroscopeSettigs.CheckCallsign.IsChecked == true ? EuroscopeSettigs.Callsign.Text : null,
                realname: EuroscopeSettigs.CheckRealName.IsChecked == true ? EuroscopeSettigs.RealName.Text : null,
                certificate: EuroscopeSettigs.CheckCertificate.IsChecked == true ? EuroscopeSettigs.Certificate.Text : null,
                password: EuroscopeSettigs.CheckPassword.IsChecked == true ? EuroscopeSettigs.Password.Password : null,
                facility: EuroscopeSettigs.CheckFacility.IsChecked == true ? EuroscopeSettigs.Facility.SelectedIndex : null,
                rating: EuroscopeSettigs.CheckRating.IsChecked == true ? EuroscopeSettigs.Rating.SelectedIndex : null,
                hoppie: EuroscopeSettigs.CheckHoppie.IsChecked == true ? EuroscopeSettigs.Hoppie.Password : null,
                plugins: EuroscopeSettigs.Plugins
                        .Where(p => p.IsEnabled)
                        .Select(p => p.PluginPath)
                        .ToList(),
                Sounds: EuroscopeSettigs.Sounds
                        .Where(s => s.IsEnabled)
                        .Select(s => new Injector.Data.Euroscope.Sound { SoundPath = s.SoundFile, SoundType = EuroscopeSettingsControl.SoundTypes.IndexOf(s.SoundType) + 1 })
                        .ToList(),


        // ------------------------------------------------------------------
        // The following code is related to handling the display dialog, which is used to show messages to the user and ask for confirmation when needed.
        // It uses a queue to handle multiple dialogs that might be triggered in a short time, so they are shown one after the other without overlapping.
        // ------------------------------------------------------------------
        // This method shows the next dialog in the queue if there is one and if the current dialog is not already open.
        // It sets the icon, text, button visibility, button content and button actions according to the data of the dialog that is being shown.
        private void ShowDisplayDialog()
        {
            if (!MainDialogHost.IsOpen && DisplayQueue.Count > 0)
            {
                DisplayStruct displayData;
                if (DisplayQueue.TryDequeue(out displayData))
                {
                    DialogHostIcon.Kind = displayData.Icon;
                    DialogHostText.Text = displayData.Text;
            
                    PrimaryDialogButton.Visibility = displayData.PrimaryButtonIsVisible ? Visibility.Visible : Visibility.Collapsed;
                    PrimaryDialogButton.IsEnabled = PrimaryDialogButton.Visibility == Visibility.Visible;
                    PrimaryDialogButton.Content = displayData.PrimaryButtonContent;
                    PrimaryDialogButtonAction = displayData.PrimaryButtonAction;

                    SecondaryDialogButton.Visibility = displayData.SecondaryButtonIsVisible ? Visibility.Visible : Visibility.Collapsed;
                    SecondaryDialogButton.IsEnabled = SecondaryDialogButton.Visibility == Visibility.Visible;
                    SecondaryDialogButton.Content = displayData.SecondaryButtonContent;
                    SecondaryDialogButtonAction = displayData.SecondaryButtonAction;

                    MainDialogHost.IsOpen = true;
        }
            }
        }

        // This queue holds the dialogs that are waiting to be shown.
        private ConcurrentQueue<DisplayStruct> DisplayQueue = new();
        // Each dialog is represented by a DisplayStruct, which contains all the necessary data to show the dialog correctly.
        private struct DisplayStruct
        {
            public PackIconKind Icon;
            public string Text;
            public bool PrimaryButtonIsVisible;
            public string PrimaryButtonContent;
            public Action PrimaryButtonAction;
            public bool SecondaryButtonIsVisible;
            public string SecondaryButtonContent;
            public Action SecondaryButtonAction;
        }
        // This enum is used to specify the type of buttons that should be shown in the dialog, which also to some extent determines the icon that is shown.
        public enum DialogButtons
        {
            Close,
            RetryClose,
            YesNo
        }
        // These variables hold the actions that should be executed when the primary or secondary button of the dialog is clicked. They are set when the dialog is shown and executed when the buttons are clicked, after which they are cleared.
        Action PrimaryDialogButtonAction;
        Action SecondaryDialogButtonAction;
            
        /// <summary>
        /// Adds a Dialog display request to the internal queue and configures icon, buttons and associated actions.
        /// </summary>
        /// <remarks>
        /// The Request is added to a queue; if no dialog is currently open and the queue only contains this request,
        /// the dialog will be displayed immediately,
        /// otherwise it will be shown after the current dialog is closed and the next one in the queue is processed.
        /// </remarks>
        /// <param name="text">Shown Dialogtext.</param>
        /// <param name="isError">Set to true if the dialog should display an error icon.</param>
        /// <param name="buttons">Specifies the buttons to be displayed (e.g., Close, YesNo) and their associated content.</param>
        /// <param name="primaryButtonAction">Optional action to be executed when the primary button is clicked.</param>
        /// <param name="secondaryButtonAction">Optional action to be executed when the secondary button is clicked.</param>
        public async void EnqueueDisplayDialog(string text, bool isError, DialogButtons buttons, 
            Action primaryButtonAction = null, Action secondaryButtonAction = null)
        {
            DisplayStruct displayStruct = new DisplayStruct();

            displayStruct.Text = text;
            if(isError)
            {
                displayStruct.Icon = PackIconKind.AlertDecagram;
            }
            else
            {
                displayStruct.Icon = buttons == DialogButtons.Close ? PackIconKind.Information : PackIconKind.QuestionMark;
            }
            
            if (buttons == DialogButtons.Close)
            {
                displayStruct.PrimaryButtonContent = "Close";
                displayStruct.PrimaryButtonIsVisible = true;
                displayStruct.SecondaryButtonContent = "Whoops how did you see this? You shouldn't!";
                displayStruct.SecondaryButtonIsVisible = false;
        }
            else if (buttons == DialogButtons.RetryClose)
        {
                displayStruct.PrimaryButtonContent = "Retry";
                displayStruct.PrimaryButtonIsVisible = true;
                displayStruct.SecondaryButtonContent = "Close";
                displayStruct.SecondaryButtonIsVisible = true;
            }
            else if (buttons == DialogButtons.YesNo)
            {
                displayStruct.PrimaryButtonContent = "Yes";
                displayStruct.PrimaryButtonIsVisible = true;
                displayStruct.SecondaryButtonContent = "No";
                displayStruct.SecondaryButtonIsVisible = true;
            }

            displayStruct.PrimaryButtonAction = primaryButtonAction;
            displayStruct.SecondaryButtonAction = secondaryButtonAction;


            DisplayQueue.Enqueue(displayStruct);

            // if the dialog is not already open and there is only one dialog in the queue (the one that was just added), show it.
            // Otherwise, it will be shown once the current dialog is closed and the next one in the queue is processed.
            if (!MainDialogHost.IsOpen && DisplayQueue.Count == 1)
            {
                ShowDisplayDialog();
            }
        }

        


        // ------------------------------------------------------------------
        // The following code is related to handling the configuration file, which is saving and loading the settings of the user.
        // ------------------------------------------------------------------

        // This method is called when the user clicks the "Save Settings" button. It collects all the settings from the UI, creates a Config object and exports it into a JSON file using the ConfigControl.
        public void OnSaveRequested()
        {
            ConfigControl.Config newConfig = new();

            //Euroscope Settings
            newConfig.thisES.Callsign = (bool)EuroscopeSettigs.CheckCallsign.IsChecked ? EuroscopeSettigs.Callsign.Text : null;
            newConfig.thisES.Realname = (bool)EuroscopeSettigs.CheckRealName.IsChecked ? EuroscopeSettigs.RealName.Text : null;
            newConfig.thisES.Certificate = (bool)EuroscopeSettigs.CheckCertificate.IsChecked ? EuroscopeSettigs.Certificate.Text : null;
            newConfig.thisES.Password = (bool)EuroscopeSettigs.CheckPassword.IsChecked ? EuroscopeSettigs.Password.Password : null;
            newConfig.thisES.Facility = (bool)EuroscopeSettigs.CheckFacility.IsChecked ? (string)EuroscopeSettigs.Facility.SelectedValue : null;
            newConfig.thisES.Rating = (bool)EuroscopeSettigs.CheckRating.IsChecked ? (string)EuroscopeSettigs.Rating.SelectedValue : null;
            newConfig.thisES.Hoppie = (bool)EuroscopeSettigs.CheckHoppie.IsChecked ? EuroscopeSettigs.Hoppie.Password : null;
            foreach(var plugin in EuroscopeSettigs.Plugins) if (plugin.IsEnabled)
            {
                newConfig.thisES.Plugins.Add(plugin.PluginPath);
            }
            foreach (var sound in EuroscopeSettigs.Sounds) if (sound.IsEnabled)
            {
                PackageInputs.EuroscopeInputs.Sound soundData = new()
                {
                    SoundPath = sound.SoundFile,
                    SoundType = EuroscopeSettingsControl.SoundTypes.IndexOf(sound.SoundType) + 1
                };
                newConfig.thisES.Sounds.Add(soundData);
            }

            //VCCS Setup
            newConfig.thisVCCS.Nickname = (bool)VccsSettings.CheckNickname.IsChecked ? VccsSettings.Nickname.Text : null;
            newConfig.thisVCCS.G2Aptt = (bool)VccsSettings.CheckG2A.IsChecked && VccsSettings.G2aPttKey != null ? VccsSettings.G2aPttKey.Value.Code : 0;
            newConfig.thisVCCS.G2Gptt = (bool)VccsSettings.CheckG2G.IsChecked && VccsSettings.G2gPttKey != null ? VccsSettings.G2gPttKey.Value.Code : 0;
            newConfig.thisVCCS.CaptureMode = (bool)VccsSettings.CheckCaptureMode.IsChecked ? (string)VccsSettings.CaptureMode.SelectedValue : null;
            newConfig.thisVCCS.CaptureDevice = (bool)VccsSettings.CheckCaptureDevice.IsChecked ? (string)VccsSettings.CaptureDevice.SelectedValue : null;
            newConfig.thisVCCS.PlaybackMode = (bool)VccsSettings.CheckPlaybackMode.IsChecked ? (string)VccsSettings.PlaybackMode.SelectedValue : null;
            newConfig.thisVCCS.PlaybackDevice = (bool)VccsSettings.CheckPlaybackDevice.IsChecked ? (string)VccsSettings.PlaybackDevice.SelectedValue : null;


            //AeroNav Setup
            newConfig.thisAN.VACC = (string)AeroNavSettings.VACC.SelectedValue;
            newConfig.thisAN.Package = (string)AeroNavSettings.Package.SelectedValue;
            newConfig.thisAN.Folder = (string)AeroNavSettings.PackageFolder.Text;

            ConfigControl.ExportIntoJson(newConfig);
        }

        // This method is called when the application starts. It checks if there is an old configuration file from a previous version of the AIRAC Downloader for Euroscope, and if so, it asks the user if they want to update it to the new format. If the user agrees, it tries to update the old config file and then imports the settings into the UI.
        private async void ConfigChecker()
        {
            if (ConfigControl.ExistsOldConfig())
            {
                EnqueueDisplayDialog("An old configuration file from a previous version of the AIRAC Downloader for Euroscope was found. Do you want to update it to the new format? (Recommended, otherwise some or all of your old settings will not be available)", false, DialogButtons.YesNo,
                    () =>
                    {
                        try
                        {
                            ConfigControl.UpdateOldConfigs();
                            ConfigImportHandler();
                        }
                        catch (Exception ex)
                        {
                            EnqueueDisplayDialog($"Error while updating old config file:\n\n{ex.Message}\n\nYou could disregard previous settings and start fresh with the new version, but if you want to keep them, please create a new config file and copy the old settings into the new format. If you need help with this, please contact the developer.", true, DialogButtons.Close);
                        }
                    }
                );
            }
            else
            {
                ConfigImportHandler();
            }
        }
        // This method is called to import the settings from the configuration file into the UI. It reads the config file using the ConfigControl, and if it is not null, it sets all the UI elements according to the values in the config file.
        private async Task ConfigImportHandler()
        {
            ConfigControl.Config newConfig = ConfigControl.ImportControl();
            
            if(newConfig != null)
            {
                //Euroscope Setup
                EuroscopeSettigs.CheckCallsign.IsChecked = newConfig.thisES.Callsign != null;
                EuroscopeSettigs.Callsign.Text = newConfig.thisES.Callsign != null ? newConfig.thisES.Callsign : string.Empty;

                EuroscopeSettigs.CheckRealName.IsChecked = newConfig.thisES.Realname != null;
                EuroscopeSettigs.RealName.Text = newConfig.thisES.Realname != null ? newConfig.thisES.Realname : string.Empty;
                
                EuroscopeSettigs.CheckCertificate.IsChecked = newConfig.thisES.Certificate != null;
                EuroscopeSettigs.Certificate.Text = newConfig.thisES.Certificate != null ? newConfig.thisES.Certificate : string.Empty;
                
                EuroscopeSettigs.CheckPassword.IsChecked = newConfig.thisES.Password != null;
                EuroscopeSettigs.Password.Password = newConfig.thisES.Password != null ? newConfig.thisES.Password : string.Empty;
                
                EuroscopeSettigs.CheckFacility.IsChecked = newConfig.thisES.Facility != null;
                EuroscopeSettigs.Facility.SelectedValue = newConfig.thisES.Facility != null ? newConfig.thisES.Facility : string.Empty;
                
                EuroscopeSettigs.CheckRating.IsChecked = newConfig.thisES.Rating != null;
                EuroscopeSettigs.Rating.SelectedValue = newConfig.thisES.Rating != null ? newConfig.thisES.Rating : string.Empty;
                
                EuroscopeSettigs.CheckHoppie.IsChecked = newConfig.thisES.Hoppie != null;
                EuroscopeSettigs.Hoppie.Password = newConfig.thisES.Hoppie != null ? newConfig.thisES.Hoppie : string.Empty;

                foreach (PackageInputs.EuroscopeInputs.Sound Sound in newConfig.thisES.Sounds)
                {
                    string name = EuroscopeSettingsControl.SoundTypes[Sound.SoundType - 1];

                    EuroscopeSettigs.Sounds.Add(new EuroscopeSettingsControl.SoundEntry
                    {
                        IsSelected = false,
                        IsEnabled = true,
                        SoundFile = Sound.SoundPath,
                        SoundType = name
                    });
                }

                foreach (string plugin in newConfig.thisES.Plugins)
                {
                    EuroscopeSettigs.Plugins.Add(new EuroscopeSettingsControl.PluginEntry
                    {
                        IsSelected = false,
                        IsEnabled = true,
                        PluginPath = plugin,
                    });
                }


                //VCCS Setup
                VccsSettings.CheckNickname.IsChecked = newConfig.thisVCCS.Nickname != null;
                VccsSettings.Nickname.Text = newConfig.thisVCCS.Nickname != null ? newConfig.thisVCCS.Nickname : string.Empty;
                
                VccsSettings.CheckG2A.IsChecked = newConfig.thisVCCS.G2Aptt != 0;
                VccsSettings.G2aPttKey = newConfig.thisVCCS.G2Aptt != 0 ? KeyboardListener.GetKeyFromCode(newConfig.thisVCCS.G2Aptt) : null;
                VccsSettings.G2A.Content = VccsSettings.G2aPttKey != null ? $"G2A PTT: {VccsSettings.G2aPttKey.Value.Name}" : "G2A PTT: Not set";

                VccsSettings.CheckG2G.IsChecked = newConfig.thisVCCS.G2Gptt != 0;
                VccsSettings.G2gPttKey = newConfig.thisVCCS.G2Aptt != 0 ? KeyboardListener.GetKeyFromCode(newConfig.thisVCCS.G2Gptt) : null;
                VccsSettings.G2G.Content = VccsSettings.G2gPttKey != null ? $"G2G PTT: {VccsSettings.G2gPttKey.Value.Name}" : "G2G PTT: Not set";

                VccsSettings.CheckCaptureMode.IsChecked = newConfig.thisVCCS.CaptureMode != null;
                VccsSettings.CaptureMode.SelectedValue = newConfig.thisVCCS.CaptureMode != null ? newConfig.thisVCCS.CaptureMode : string.Empty;
                
                VccsSettings.CheckCaptureDevice.IsChecked = newConfig.thisVCCS.CaptureDevice != null;
                VccsSettings.CaptureDevice.SelectedValue = newConfig.thisVCCS.CaptureDevice != null ? newConfig.thisVCCS.CaptureDevice : string.Empty;
                
                VccsSettings.CheckPlaybackMode.IsChecked = newConfig.thisVCCS.PlaybackMode != null;
                VccsSettings.PlaybackMode.SelectedValue = newConfig.thisVCCS.PlaybackMode != null ? newConfig.thisVCCS.PlaybackMode : string.Empty;
                
                VccsSettings.CheckPlaybackDevice.IsChecked = newConfig.thisVCCS.PlaybackDevice != null;
                VccsSettings.PlaybackDevice.SelectedValue = newConfig.thisVCCS.PlaybackDevice != null ? newConfig.thisVCCS.PlaybackDevice : string.Empty;


                //AeroNav Setup
                while(AeroNavSettings.VACC.Items.Count == 0 || AeroNavSettings.Package.Items.Count == 0)
                {
                    // wait for the aero nav settings to load the vaccs and packages
                    await Task.Delay(500);
                }
                AeroNavSettings.VACC.SelectedValue = newConfig.thisAN.VACC != null ? newConfig.thisAN.VACC : string.Empty;
                AeroNavSettings.Package.SelectedValue = newConfig.thisAN.Package != null ? newConfig.thisAN.Package : string.Empty;
                AeroNavSettings.PackageFolder.Text = newConfig.thisAN.Folder != null ? newConfig.thisAN.Folder : string.Empty;
            }
        }

        // dragging the window
        private bool RestoreIfMoved;
        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
                return;
            }
            else if (WindowState == WindowState.Maximized)
            {
                RestoreIfMoved = true;
                return;
            }

            DragMove();
        }
        private void Window_MouseUp(object sender, MouseButtonEventArgs e)
        {
            RestoreIfMoved = false;
        }
        private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (RestoreIfMoved)
            {
                RestoreIfMoved = false;

                double percentHorizontal = e.GetPosition(this).X / ActualWidth;
                double targetHorizontal = RestoreBounds.Width * percentHorizontal;

                double percentVertical = e.GetPosition(this).Y / ActualHeight;
                double targetVertical = RestoreBounds.Height * percentVertical;

                WindowState = WindowState.Normal;

                POINT lMousePosition;
                GetCursorPos(out lMousePosition);

                Left = lMousePosition.X - targetHorizontal;
                Top = lMousePosition.Y - targetVertical;

                DragMove();
            }
        }

        // helper method to get the cursor position
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GetCursorPos(out POINT lpPoint);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT(int x, int y)
        {
            public int X = x;
            public int Y = y;
        }


        // minimizing and closing the window
        private void Window_StateChanged(object sender, EventArgs e)
        {
            MaximizeOrUnMaximizeWindowButtonIcon.Kind = WindowState != WindowState.Maximized ? PackIconKind.Maximize : PackIconKind.WindowRestore;
        }
        private void MinimizeWindow_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }
        private void MaximizeOrUnMaximizeWindow_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }
        private void CloseWindow_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        
    }
}