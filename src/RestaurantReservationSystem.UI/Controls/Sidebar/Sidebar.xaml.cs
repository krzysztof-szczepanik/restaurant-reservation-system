using System.Windows;
using System.Windows.Controls;

namespace RestaurantReservationSystem.UI.Controls.Sidebar {

    /// <summary>
    /// Provides feature navigation and sends destination requests to the containing window.
    /// </summary>
    public partial class Sidebar : UserControl {

        // EVENTS:
        public event EventHandler<string>? NavigationRequested;


        // CONSTRUCTORS:
        public Sidebar() {
            InitializeComponent();
        }


        // METHODS:

        /// <summary>
        /// Notifies subscribers that a feature destination was selected.
        /// </summary>
        /// <param name="destination">The destination identifier sent to the navigation subscribers.</param>
        private void RequestNavigation(string destination) {
            NavigationRequested?.Invoke(this, destination);
        }


        // EVENT HANDLERS:
        private void Today_Checked(object sender, RoutedEventArgs e) {
            RequestNavigation("Today");
        }

        private void Reservations_Checked(object sender, RoutedEventArgs e) {
            RequestNavigation("Reservations");
        }

        private void Tables_Checked(object sender, RoutedEventArgs e) {
            RequestNavigation("Tables");
        }

        private void Settings_Checked(object sender, RoutedEventArgs e) {
            RequestNavigation("Settings");
        }

        /// <summary>
        /// Checks the Reservations navigation option programmatically.
        /// </summary>
        public void SelectReservations() {
            ReservationsNavigationButton.IsChecked = true;
        }
    }
}