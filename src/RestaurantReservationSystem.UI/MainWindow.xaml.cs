using Microsoft.Extensions.DependencyInjection;
using RestaurantReservationSystem.Application.Interfaces;
using RestaurantReservationSystem.UI.Controls;
using RestaurantReservationSystem.UI.Features.InitialSetup;
using RestaurantReservationSystem.UI.Features.Reservations;
using RestaurantReservationSystem.UI.Features.Settings;
using RestaurantReservationSystem.UI.Features.Tables;
using RestaurantReservationSystem.UI.Features.Today;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RestaurantReservationSystem.UI {

    /// <summary>
    /// Hosts the main feature views, navigation sidebar, and dialog stack, and coordinates initial setup.
    /// </summary>
    public partial class MainWindow : Window {

        // CONSTANTS:
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_DLGMODALFRAME = 0x00000001;

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_FRAMECHANGED = 0x0020;

        private const int TITLE_BAR_COLOR = 0x00EFE7E0;


        // FIELDS:
        private bool _initialSetupSaving;


        // PROPERTIES:
        public DialogHost DialogHost => MainDialogHost;


        // CONSTRUCTORS:

        /// <summary>
        /// Initializes the window and schedules native title bar customization and the first configuration check.
        /// </summary>
        public MainWindow() {
            InitializeComponent();

            SourceInitialized += (_, _) => ConfigureTitleBar();
            Loaded += MainWindow_Loaded;
        }


        // WINDOW CONFIGURATION:

        /// <summary>
        /// Updates the native window frame style, refreshes the frame, and applies the configured caption color.
        /// </summary>
        private void ConfigureTitleBar() {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();

            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | WS_EX_DLGMODALFRAME));
            SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_FRAMECHANGED);

            int captionColor = TITLE_BAR_COLOR;
            DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionColor, sizeof(int));
        }


        // NAVIGATION:

        /// <summary>
        /// Replaces the main content with a new feature view for a recognized destination.
        /// </summary>
        /// <param name="destination">The sidebar destination: Today, Reservations, Tables, or Settings.</param>
        private void NavigateTo(string destination) {
            switch (destination) {
                case "Today":
                    MainContentArea.Content = new TodayView();
                    break;

                case "Reservations":
                    MainContentArea.Content = new ReservationsView();
                    break;

                case "Tables":
                    MainContentArea.Content = new TablesView();
                    break;

                case "Settings":
                    MainContentArea.Content = new SettingsView();
                    break;
            }
        }

        /// <summary>
        /// Selects Reservations in the sidebar and opens the reservation browser.
        /// </summary>
        public void NavigateToReservations() {
            MainSidebar.SelectReservations();
            NavigateTo("Reservations");
        }

        // EVENT HANDLERS:

        /// <summary>
        /// Checks for initial configuration on first load and opens Today or starts setup accordingly.
        /// Reports an exception and closes the window if the configuration cannot be loaded.
        /// </summary>
        /// <param name="sender">The source of the event.</param>
        /// <param name="e">The event data.</param>
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e) {
            Loaded -= MainWindow_Loaded;

            try {
                using var scope = App.ServiceProvider.CreateScope();
                var configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();

                var configuration = await configurationService.GetAsync();

                if (configuration is null) {
                    ShowInitialSetup();
                    return;
                }

                NavigateTo("Today");
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to load application configuration.\n\n{ex.Message}",
                    "Configuration Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Close();
            }
        }

        private void Sidebar_NavigationRequested(object sender, string destination) {
            NavigateTo(destination);
        }


        // HELPER METHODS:

        /// <summary>
        /// Clears the current view and hosts the initial setup form with its save request wired to the configuration service flow.
        /// </summary>
        internal void ShowInitialSetup() {
            MainContentArea.Content = null;

            var dialog = new InitialSetupDialog();

            dialog.SaveRequested += async (_, _) => {
                await SaveInitialSetupAsync(dialog);
            };

            MainDialogHost.Show(dialog);
        }

        /// <summary>
        /// Submits the form's configuration and prevents concurrent submissions. On success, closes all dialogs and opens Today.
        /// </summary>
        /// <param name="dialog">The setup form holding the settings to save.</param>
        /// <returns>A task that completes after the save attempt or immediately if one is already in progress.</returns>
        /// <remarks>
        /// Reports a failed result as a warning and an exception as an error.
        /// </remarks>
        private async Task SaveInitialSetupAsync(InitialSetupDialog dialog) {
            if (_initialSetupSaving) {
                return;
            }

            _initialSetupSaving = true;

            try {
                var configuration = dialog.GetConfiguration();

                using var scope = App.ServiceProvider.CreateScope();
                var configurationService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();

                var result = await configurationService.SaveInitialAsync(configuration);

                if (!result.IsSuccess) {
                    MessageBox.Show(
                        "Failed to save initial configuration. Please check the selected fields.",
                        "Initial Setup Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    return;
                }

                MainDialogHost.CloseAll();
                NavigateTo("Today");
            } catch (Exception ex) {
                MessageBox.Show(
                    $"Failed to save initial configuration.\n\n{ex.Message}",
                    "Initial Setup Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            } finally {
                _initialSetupSaving = false;
            }
        }


        // NATIVE METHODS:
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr newStyle);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);
    }
}